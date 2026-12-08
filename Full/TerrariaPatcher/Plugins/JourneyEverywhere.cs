using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using PluginLoader;
using Terraria;

namespace TildemancerPlugins
{
    [PluginDescription("Unlocks the Journey mode research and power menu on any character, in any world. On a server the " +
                       "powers still go through it, so any the server has locked down with a journeypermission_ line in " +
                       "serverconfig.txt will not take, and what you research is tracked on your own client.")]
    public class JourneyModeUnlocked : PluginBase, IPluginPlayerUpdateBuffs
    {
        [SettingDescription("Says in chat whether the Journey mode menu was unlocked.")]
        private static readonly Setting<bool> ShowChatMessage = true;

        /// <summary>
        /// Where the game's check was changed, to change it back when switched off.
        /// </summary>
        private IntPtr patchedAt = IntPtr.Zero;

        public JourneyModeUnlocked() : base(enabledByDefault: false)
        {
            // Switched off, the menu is locked again at once, and switched on again it is unlocked again.
            EnabledChanged += () =>
            {
                _attempted = false;
                if (Enabled || patchedAt == IntPtr.Zero) return;

                if (WriteByte(patchedAt, 0x74)) patchedAt = IntPtr.Zero;
                Main.CreativeMenu.CloseMenu();
            };
        }

        private static readonly byte[] Aob = new byte[] { 0x74, 0x10, 0x8B, 0xCE, 0x33, 0xD2, 0xE8 };

        private bool _attempted;
		
        public void OnPlayerUpdateBuffs(Player player)
        {
            if (_attempted || player == null || player.whoAmI != Main.myPlayer)
                return;

            _attempted = true;

            try
            {
                var patched = TryApplyPatch();
                if (patched && ShowChatMessage)
                {
                    Main.NewText("O menu do modo Jornada foi liberado. Divirta-se!");
                }
                else if (!patched && ShowChatMessage)
                {
                    Main.NewText("O menu do modo Jornada não foi liberado: o plugin não é compatível com esta versão do jogo.");
                }
            }
            catch (Exception ex)
            {
                if (ShowChatMessage)
                    Main.NewText("O menu do modo Jornada não foi liberado por causa de um erro: " + ex.GetType().Name);
            }
        }

        private bool TryApplyPatch()
        {
            Type creativeUiType = Type.GetType("Terraria.GameContent.Creative.CreativeUI, Terraria");
            if (creativeUiType == null)
                return false;

            MethodInfo draw = creativeUiType.GetMethod("Draw",
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            if (draw == null)
                return false;

            RuntimeHelpers.PrepareMethod(draw.MethodHandle);

            IntPtr entry = draw.MethodHandle.GetFunctionPointer();
            IntPtr codeStart = FollowJumps(entry);

            const int scanSize = 0x3000;

            IntPtr found = FindPattern(codeStart, scanSize, Aob);
            if (found == IntPtr.Zero)
                return false;

            byte[] check = new byte[Aob.Length];
            Marshal.Copy(found, check, 0, check.Length);
            for (int i = 0; i < Aob.Length; i++)
            {
                if (check[i] != Aob[i])
                    return false;
            }

            if (!WriteByte(found, 0x76)) return false;

            patchedAt = found;
            return true;
        }

        private static IntPtr FindPattern(IntPtr start, int length, byte[] pattern)
        {
            if (start == IntPtr.Zero || length <= 0 || pattern == null || pattern.Length == 0)
                return IntPtr.Zero;

            byte[] buf = new byte[length];
            Marshal.Copy(start, buf, 0, buf.Length);

            for (int i = 0; i <= buf.Length - pattern.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                {
                    if (buf[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                    return Add(start, i);
            }

            return IntPtr.Zero;
        }

        private static IntPtr Add(IntPtr p, int offset)
        {
            return new IntPtr(p.ToInt64() + offset);
        }

        private static bool WriteByte(IntPtr address, byte value)
        {
            uint oldProtect;
            if (!VirtualProtect(address, (UIntPtr)1, PAGE_EXECUTE_READWRITE, out oldProtect))
                return false;

            try
            {
                Marshal.WriteByte(address, value);
                FlushInstructionCache(GetCurrentProcess(), address, (UIntPtr)1);
                return true;
            }
            finally
            {
                uint _;
                VirtualProtect(address, (UIntPtr)1, oldProtect, out _);
            }
        }

        private static IntPtr FollowJumps(IntPtr p)
        {
            if (p == IntPtr.Zero)
                return p;

            byte[] b = new byte[16];
            Marshal.Copy(p, b, 0, b.Length);

            if (b[0] == 0xE9)
            {
                int rel = BitConverter.ToInt32(b, 1);
                return Add(p, 5 + rel);
            }

            if (b[0] == 0xEB)
            {
                sbyte rel8 = unchecked((sbyte)b[1]);
                return Add(p, 2 + rel8);
            }

            if (b[0] == 0x48 && b[1] == 0xB8 && b[10] == 0xFF && b[11] == 0xE0)
            {
                long target = BitConverter.ToInt64(b, 2);
                return new IntPtr(target);
            }

            if (b[0] == 0x49 && b[1] == 0xBB && b[10] == 0x41 && b[11] == 0xFF && b[12] == 0xE3)
            {
                long target = BitConverter.ToInt64(b, 2);
                return new IntPtr(target);
            }

            if (b[0] == 0xFF && b[1] == 0x25)
            {
                int disp = BitConverter.ToInt32(b, 2);

                if (IntPtr.Size == 8)
                {
                    IntPtr ripTargetPtr = Add(p, 6 + disp);
                    long target = Marshal.ReadInt64(ripTargetPtr);
                    return new IntPtr(target);
                }
                else
                {
                    IntPtr absPtr = new IntPtr(disp);
                    int target = Marshal.ReadInt32(absPtr);
                    return new IntPtr(target);
                }
            }

            return p;
        }

        private const uint PAGE_EXECUTE_READWRITE = 0x40;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualProtect(IntPtr lpAddress, UIntPtr dwSize, uint flNewProtect, out uint lpflOldProtect);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FlushInstructionCache(IntPtr hProcess, IntPtr lpBaseAddress, UIntPtr dwSize);
    }
}
