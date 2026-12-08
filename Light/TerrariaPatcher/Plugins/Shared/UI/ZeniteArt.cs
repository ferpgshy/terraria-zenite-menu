using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The Zênite's pixel art, kept as text: the ZÊNITE lettering under the game's logo, and the world creation
    /// icons the game has none for. Each letter of a row is a pixel of the palette beside it, a dot an empty one.
    /// Made by the session's art script from the game's own pixel grid; drawn by <see cref="PixelArt"/>.
    /// </summary>
    public static class ZeniteArt
    {
        public sealed class Picture
        {
            public readonly string[] Rows;
            public readonly Dictionary<char, Color> Palette;

            public Picture(string[] rows, Dictionary<char, Color> palette)
            {
                Rows = rows;
                Palette = palette;
            }
        }

        public static readonly Dictionary<string, Picture> All = new Dictionary<string, Picture>
        {
            { "Zenite", new Picture(new[]
            {
                "........................................................................................................................",
                ".............................aaaaaa.....................................................................................",
                "...........................aaabbbbaaa...................................................................................",
                "..........................aabbbccbbbaa..................................................................................",
                ".........................aabbccddccbbaa.................................................................................",
                ".........................abbcddddddcbbaa................................................................................",
                ".........................abcdddeedddcbb.................................................................................",
                ".........................abffeebbeeffebaaa................................................................aaaaaaaa......",
                ".........................abeebbbbbbffbbbbaa.........................aaaaaaa............aaaaaaaaa.....aaaaaabbbbbbaa.....",
                "...........aaaaaaaa......abbbbbbbbbffcccbb..................aaaaaaaaabbbbbaa......aaaaaabbbbbbbaa..aaabbbbbbccccbba.....",
                ".....aaaaaaabbbbbbaa...aaaabbbbccccfffffeba................aabbbbbbabbcccbbaaaaaaaabbbbbbcccccbbaaaabbbcccccffffcba.....",
                "..aaaabbbbbbbccccbba...abbbbcccggggggggebbh................abbccccbabcgggcbaabbbbbbbcccccgggggebabbbbccgggggggggeba.....",
                "..abbbbccccccggggcba...abcccgggeeeeeeeebbaaaaaaaaaaa.......abcggggbabgggggbbbbccccccggggggggeebbabcccgggeeeeeeeebba.....",
                "..abcccggggeegggggba...abggggeebbbbbbbbbaa.abbbbbbbaa......abgggggbabgggggbbccgggggggggeeeeebbbaabggggeebbbbbbbbbaa.....",
                "..abeeeeeeebbggggeba..aabggggbbbaaaaaaaaa..abcccccbbaa.....abgggggbabgggggbbgggggegggggbbbbbbaaabbggggbbbaaaaaaaaa......",
                "..abbbbbbbbbbiiiibba..abbiiiibaaaaaaaaa....abiiiiicbbaaa...abiiiiibabiiiiibbeeeeebeiiiibaaaaaa.abciiiibaaaaaaaaa........",
                "..aaaaaaaabbciiiebaa..abciiiibaabbbbbba....abiiiiiicbbbaa..abeiiiibabiiiiibbbbbbbbbiiiiba......abiiiiibabbbbbbb.........",
                "........aabciiiebba...abiiiiibbbbccccba....abiiiieiiccbbaa.abbiiiibabiiiiibaaaaaaabiiiiba......abiiiiibbbcccceba........",
                "........abbjjjjbbaa..aabjjjjjccccjjeeba....abjjjjbejjjcbbaaaabjjjjbabjjjjjba.....abjjjjba.....aabjjjjjcccjjeebbh........",
                ".......aabcjjjebaa...abbjjjjjjjjeeebbba....abjjjjbbejjjcbbaaabjjjjbabjjjjjba.....abjjjjba.....abbjjjjjjjjeebbbaa........",
                ".......abbjjjjbba....abcjjjjjjeebbbbaaaaaaaabjjjjbbbejjjcbbaabjjjjbabjjjjjba.....abjjjjbaa....abcjjjjjeeebbbaaa.aaaaaa..",
                "......aabcjjjebaa....abejjjjjebbbaaaa.aabbbbbjjjjcbbbejjjcbbabjjjjbabjjjjjba.....abjjjjbba....abejjjjjbbbbaaa..aabbbba..",
                "......abbkkkkbba.....abbkkkkkbbaaa...aabbccbbkkkkkbabbekkkcbbbkkkkbabkkkkkba.....abkkkkcba....abbkkkkkbaaaa...aabbccba..",
                ".....aabckkkebaa.....aabekkkkbba.....abbckkcbkkkkkbaabbekkkcbbkkkkbabkkkkkba.....abkkkkkba....aabkkkkkbaa....aabbckkba..",
                ".....abbkkkkbba....aaaabbkkkkcba...aaabckkkebkkkkkbaaabbekkkcbkkkkbabkkkkkba.....abkkkkkba.....abekkkkbba...aabbckkkba..",
                "....aabckkkebaaaaaaabbbbbkkkkkba.aaabbbkkkkbbkkkkkba.aabbekkkckkkkbabkkkkkbaa....abkkkkkba.....abbkkkkcba.aaabbckkkkba..",
                "....abbllllbbaaabbbbbccbblllllbaaabbbcclllebblllllba..aabbelllllllbablllllbba....ablllllba.....aablllllbaaabbbclllleba..",
                "....abcllllbbbbbbccccllcblllllbbbbbccllllebbblllllba...aabbellllllbbbellllcba....ablllllbaa.....ablllllbbbbbccllllebba..",
                "....ablllllccccccllllllebellllccccclllleebbablllllba....aabbelllllcbbblllllba....ablllllbba.....abellllccccclllleebbaa..",
                "....abllllllllllllleeeebbbllllllllllleebbbaabellllba.....aabbelllllbablllllba....abellllcba.....abbllllllllllleebbbaa...",
                "....abmmmmmmeeeeeeebbbbbabeemmmmmmeeebbbaaaabbeeeeba......aabbemmmebabmmmmmba....abbmmmmmba.....aabeemmmmmmeeebbbaaa....",
                "....abeeeeeebbbbbbbbaaaaabbbeeeeeebbbbaaa..aabbbbbba.......aabbeeebbabeeeeeba....aabeeeeeba......abbbeeeeeebbbbaaa......",
                "....abbbbbbbbaaaaaaaa...aaabbbbbbbbaaaa.....aaaaaaaa........aabbbbbaabbbbbbba.....abbbbbbba......aaabbbbbbbbaaaa........",
                "....aaaaaaaaaa............aaaaaaaaaa.........................aaaaaaaaaaaaaaaa.....aaaaaaaaa........aaaaaaaaaa...........",
                "........................................................................................................................",
                "........................................................................................................................",
                "........................................................................................................................"
            }, new Dictionary<char, Color> { { 'a', new Color(90, 46, 140, 255) }, { 'b', new Color(48, 22, 8, 255) }, { 'c', new Color(255, 252, 230, 255) }, { 'd', new Color(255, 248, 206, 255) }, { 'e', new Color(150, 80, 16, 255) }, { 'f', new Color(255, 236, 150, 255) }, { 'g', new Color(255, 214, 92, 255) }, { 'h', new Color(20, 6, 30, 130) }, { 'i', new Color(250, 196, 66, 255) }, { 'j', new Color(240, 176, 48, 255) }, { 'k', new Color(226, 152, 36, 255) }, { 'l', new Color(206, 128, 28, 255) }, { 'm', new Color(180, 104, 22, 255) } }) },
            { "SeedRandom", new Picture(new[]
            {
                "................",
                ".......aa...aa..",
                "......abba.abba.",
                "......abbbabba..",
                ".......abbbba...",
                "........abba....",
                ".........cc.....",
                "......ccccccc...",
                ".....cdeeeeddc..",
                "....cdeddddeddc.",
                "....cdddddeeddc.",
                "....cddddeedddc.",
                "....cfdddddddfc.",
                ".....cfddeddfc..",
                "......ccccccc...",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(12, 97, 35, 255) }, { 'b', new Color(110, 205, 70, 255) }, { 'c', new Color(48, 30, 18, 255) }, { 'd', new Color(156, 110, 72, 255) }, { 'e', new Color(255, 246, 214, 255) }, { 'f', new Color(112, 76, 48, 255) } }) },
            { "SeedTyped", new Picture(new[]
            {
                "...........aa...",
                "..........abba..",
                ".........abbca..",
                "..aaaaaaabbca...",
                "..adddddabca....",
                "..adeeeabbca....",
                "..adddabbcaa....",
                "..adeeabcada....",
                "..addaacadda....",
                "..adeafaeeda....",
                "..addaadddda....",
                "..adeeeeeeda....",
                "..adddddddda....",
                "..agggggggga....",
                "..aaaaaaaaaa....",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(52, 38, 26, 255) }, { 'b', new Color(250, 250, 255, 255) }, { 'c', new Color(170, 180, 205, 255) }, { 'd', new Color(240, 228, 192, 255) }, { 'e', new Color(150, 132, 104, 255) }, { 'f', new Color(25, 25, 40, 255) }, { 'g', new Color(196, 178, 136, 255) } }) },
            { "SeedFamous", new Picture(new[]
            {
                ".......aa.......",
                "......abba......",
                "......abca......",
                ".....abbbba.....",
                "aaaaaabbbbaaaaa.",
                "adbbbbbcbbbbbda.",
                ".adbbbbbbbbbda..",
                "..adbbbbbbbda...",
                "...abbbbbbba....",
                "...abbbdbbba....",
                "..abbdaadbba....",
                "..abda..adba....",
                ".abda....adba...",
                ".aaa......aaa...",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(92, 56, 8, 255) }, { 'b', new Color(255, 212, 64, 255) }, { 'c', new Color(255, 252, 210, 255) }, { 'd', new Color(214, 140, 24, 255) } }) },
            { "SizeTiny", new Picture(new[]
            {
                "................",
                "................",
                "................",
                "................",
                "................",
                "......aaaa......",
                ".....abcdda.....",
                ".....abeefa.....",
                ".....aghija.....",
                "......aaaa......",
                "................",
                "................",
                "................",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(40, 42, 51, 255) }, { 'b', new Color(209, 209, 209, 179) }, { 'c', new Color(245, 245, 245, 255) }, { 'd', new Color(163, 163, 163, 128) }, { 'e', new Color(34, 168, 81, 255) }, { 'f', new Color(25, 123, 60, 255) }, { 'g', new Color(143, 125, 113, 255) }, { 'h', new Color(151, 107, 75, 255) }, { 'i', new Color(120, 85, 60, 255) }, { 'j', new Color(105, 93, 84, 255) } }) },
            { "SizeHuge", new Picture(new[]
            {
                "............aaa.",
                ".b...ccccc.addea",
                "...cfgghiifadea.",
                "..cjkklmmnioaa..",
                "..fkggimpnljf...",
                ".ckkggjlnl..jc..",
                ".ck.jj..q...jc..",
                ".chnnllnrnlnic..",
                ".csmpnpmmpmpsc..",
                ".ciltrlllrllic..",
                "..uvrtttrtqvu...",
                "..cwvqrqqrvwc...",
                "...cuxxxxxuc....",
                ".....ccccc......",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(60, 56, 40, 255) }, { 'b', new Color(255, 255, 255, 255) }, { 'c', new Color(40, 42, 51, 255) }, { 'd', new Color(236, 232, 200, 255) }, { 'e', new Color(190, 182, 140, 255) }, { 'f', new Color(81, 77, 77, 204) }, { 'g', new Color(245, 245, 245, 255) }, { 'h', new Color(151, 176, 158, 255) }, { 'i', new Color(89, 131, 100, 255) }, { 'j', new Color(163, 163, 163, 128) }, { 'k', new Color(209, 209, 209, 179) }, { 'l', new Color(12, 97, 35, 255) }, { 'm', new Color(27, 207, 90, 255) }, { 'n', new Color(25, 123, 60, 255) }, { 'o', new Color(121, 121, 121, 128) }, { 'p', new Color(34, 168, 81, 255) }, { 'q', new Color(86, 62, 44, 255) }, { 'r', new Color(120, 85, 60, 255) }, { 's', new Color(95, 144, 113, 255) }, { 't', new Color(151, 107, 75, 255) }, { 'u', new Color(79, 72, 69, 255) }, { 'v', new Color(126, 114, 105, 255) }, { 'w', new Color(96, 86, 78, 255) }, { 'x', new Color(117, 107, 99, 255) } }) },
            { "SizeMega", new Picture(new[]
            {
                "................",
                ".....aaaaa....b.",
                ".b.acddeffca....",
                "..aghhijjkfla...",
                "..chddfjmkigc...",
                ".ahhddgiki..ga..",
                ".ah.gg..n...ga..",
                ".aekkiikokikfa..",
                "ppqjmkmjjmjmqapp",
                "prrpsoiiioiiprrp",
                ".ptrrppsopprrtp.",
                "..ppttrrrrttpp..",
                "...apppppppp....",
                ".....aaaaa......",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(40, 42, 51, 255) }, { 'b', new Color(255, 255, 230, 255) }, { 'c', new Color(81, 77, 77, 204) }, { 'd', new Color(245, 245, 245, 255) }, { 'e', new Color(151, 176, 158, 255) }, { 'f', new Color(89, 131, 100, 255) }, { 'g', new Color(163, 163, 163, 128) }, { 'h', new Color(209, 209, 209, 179) }, { 'i', new Color(12, 97, 35, 255) }, { 'j', new Color(27, 207, 90, 255) }, { 'k', new Color(25, 123, 60, 255) }, { 'l', new Color(121, 121, 121, 128) }, { 'm', new Color(34, 168, 81, 255) }, { 'n', new Color(86, 62, 44, 255) }, { 'o', new Color(120, 85, 60, 255) }, { 'p', new Color(80, 48, 10, 255) }, { 'q', new Color(95, 144, 113, 255) }, { 'r', new Color(255, 200, 70, 255) }, { 's', new Color(151, 107, 75, 255) }, { 't', new Color(200, 130, 30, 255) } }) },
            { "ModeCalm", new Picture(new[]
            {
                "...........aaa..",
                "......b..b...a..",
                ".....bcbbcb.aaa.",
                ".....bdeedb.....",
                ".....bdeedb.....",
                ".....bdffdb.....",
                "....bfddddfb....",
                "....bddddddb....",
                "....bbbddbbb....",
                "....efddddfe....",
                ".....efccfe.....",
                "......eeee......",
                "................",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(190, 255, 200, 255) }, { 'b', new Color(46, 104, 56, 255) }, { 'c', new Color(176, 236, 170, 255) }, { 'd', new Color(226, 255, 222, 255) }, { 'e', new Color(16, 52, 24, 255) }, { 'f', new Color(140, 208, 140, 255) } }) },
            { "ModeLegendary", new Picture(new[]
            {
                "....a..a..a.....",
                "....aaaaaaa.....",
                "....abaaaba.....",
                "....ccccccc.....",
                ".....dedded.....",
                ".....dfggfd.....",
                ".....dfhhfd.....",
                "....dhffffhd....",
                "....dfiffifd....",
                "....dfiffifd....",
                "....ghffffhg....",
                ".....gheehg.....",
                "......gggg......",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(255, 205, 60, 255) }, { 'b', new Color(255, 250, 200, 255) }, { 'c', new Color(120, 70, 10, 255) }, { 'd', new Color(26, 16, 30, 255) }, { 'e', new Color(120, 30, 40, 255) }, { 'f', new Color(74, 52, 82, 255) }, { 'g', new Color(10, 6, 12, 255) }, { 'h', new Color(50, 34, 58, 255) }, { 'i', new Color(255, 170, 40, 255) } }) },
            { "EvilMixed", new Picture(new[]
            {
                "................",
                "................",
                "................",
                "......aab.......",
                ".....cdebf......",
                "....cdegbf......",
                "...hcdegbii.....",
                "..jkcldebfmi....",
                "..jnojldbmfi....",
                "...jpkccbffq....",
                "....rnosbfq.....",
                "....rtptbfq.....",
                ".....rr.bq......",
                "........b.......",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(55, 35, 71, 255) }, { 'b', new Color(30, 10, 20, 255) }, { 'c', new Color(32, 22, 41, 255) }, { 'd', new Color(72, 53, 87, 255) }, { 'e', new Color(103, 77, 98, 255) }, { 'f', new Color(144, 38, 38, 255) }, { 'g', new Color(129, 101, 139, 255) }, { 'h', new Color(90, 76, 50, 255) }, { 'i', new Color(80, 21, 21, 255) }, { 'j', new Color(45, 37, 23, 255) }, { 'k', new Color(185, 165, 127, 255) }, { 'l', new Color(90, 90, 90, 255) }, { 'm', new Color(174, 62, 61, 255) }, { 'n', new Color(134, 114, 74, 255) }, { 'o', new Color(116, 94, 97, 255) }, { 'p', new Color(94, 76, 78, 255) }, { 'q', new Color(48, 11, 11, 255) }, { 'r', new Color(41, 27, 29, 255) }, { 's', new Color(146, 118, 121, 255) }, { 't', new Color(67, 47, 49, 255) } }) },
            { "EvilNone", new Picture(new[]
            {
                "..........a.....",
                ".........aba....",
                "..........a.....",
                ".....cc.........",
                "....cddc..cc....",
                "...cdddec.cdc...",
                "...cdddeccddec..",
                "....cdeecddeec..",
                ".....ccecdeec...",
                ".......ceccc....",
                ".......cec......",
                "......cfffc.....",
                ".....cffgffc....",
                "......ccccc.....",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(220, 255, 255, 255) }, { 'b', new Color(255, 255, 255, 255) }, { 'c', new Color(20, 60, 24, 255) }, { 'd', new Color(140, 230, 90, 255) }, { 'e', new Color(50, 150, 60, 255) }, { 'f', new Color(150, 105, 70, 255) }, { 'g', new Color(110, 75, 50, 255) } }) },
            { "EvilHallow", new Picture(new[]
            {
                "......a.........",
                ".....aba........",
                ".....aca...a....",
                "....abcca.ada...",
                "....accca.adda..",
                "..a.accea.adda..",
                ".adaacceaabdda..",
                ".addaceeaadffa..",
                ".abdaceeadffa...",
                "..adfaceadfa....",
                "..affaeeafa.....",
                "...aaaaaaa......",
                "..aggggggga.....",
                "...aaaaaaa......",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(70, 30, 80, 255) }, { 'b', new Color(255, 255, 255, 255) }, { 'c', new Color(255, 170, 230, 255) }, { 'd', new Color(150, 240, 255, 255) }, { 'e', new Color(220, 90, 190, 255) }, { 'f', new Color(60, 170, 230, 255) }, { 'g', new Color(240, 220, 140, 255) } }) },
            { "EvilEverywhere", new Picture(new[]
            {
                "................",
                ".....aaaaa......",
                "...abccdeeba....",
                "..afgghheeefa...",
                "..bgcchheeefb...",
                ".aggccfhee..fa..",
                ".ag.ff..i...fa..",
                ".adhhhhhjeeeea..",
                ".ahhhhhheeeeea..",
                ".ahhkjhhejeeea..",
                "..lmjkkkjkiml...",
                "..anmijiijmna...",
                "...alooooola....",
                ".....aaaaa......",
                "................",
                "................"
            }, new Dictionary<char, Color> { { 'a', new Color(40, 42, 51, 255) }, { 'b', new Color(90, 40, 80, 204) }, { 'c', new Color(170, 120, 170, 255) }, { 'd', new Color(151, 176, 158, 255) }, { 'e', new Color(200, 50, 60, 255) }, { 'f', new Color(90, 40, 80, 128) }, { 'g', new Color(90, 40, 80, 179) }, { 'h', new Color(130, 70, 160, 255) }, { 'i', new Color(86, 62, 44, 255) }, { 'j', new Color(120, 85, 60, 255) }, { 'k', new Color(151, 107, 75, 255) }, { 'l', new Color(79, 72, 69, 255) }, { 'm', new Color(126, 114, 105, 255) }, { 'n', new Color(96, 86, 78, 255) }, { 'o', new Color(117, 107, 99, 255) } }) }
        };
    }
}
