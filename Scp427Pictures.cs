using System.Text;

namespace ScpExpansion.Items;

/// <summary>
/// Grafiki 2D medalionu zapisane jako siatki kolorów. Gra nie przyjmuje obrazków od serwera,
/// więc rysujemy je w hincie z kolorowych bloków. Kropka to przezroczystość, litera to kolor z palety.
/// </summary>
public static class Scp427Pictures
{
    /// <summary>Zamknięty medalion.</summary>
    public static readonly string Closed = Build(
        new[] { "9AB", "344", "789", "BCC", "223", "567", "89A", "678", "ABB", "456", "DEE", "CDD" },
        "..............dlecdejhecdegk..............",
        "...............lifdgidfachki..............",
        "...............addldddidlla...............",
        "...............lghcegdefchi...............",
        "...............djeeeadeeeedi..............",
        "...............gfeeegdeeeeld..............",
        "...............gijeegleebad...............",
        "................addldllllah...............",
        "..................ffccfj..................",
        "...................adga...................",
        "...................ilda...................",
        "...............aiidddddiiaa...............",
        ".............dllaihcfhffcgilda............",
        "...........lllcgccgaaaachhcjddd...........",
        "..........klgggagcfjhcfjfgcgcfdld.........",
        "........lkdgaicjjcbcjhgebhefggcgll........",
        ".......lkggdigajbibceefjhjeffaagfld.......",
        "......dkhadhcgjafgfhfjfhgbcbghjgghad......",
        ".....ilgadfjgbbfaagjjjbgggfbehbbggcid.....",
        ".....licdhajghffbiljejeiajjjfgefhcghla....",
        "....iafihjhdghffbgkhbfbdgebbbchheegccd....",
        "....dcadgacgdijhfjlijhhdhefehgcjfhcacdd...",
        "...iihifhjgikkgfajiifcagjhbjiiacfbjaccd...",
        "...dfgccfbhfhlkghgiaggiifcjddgbfbbjfgcii..",
        ".iadhgjgfhffjfdgaaifiifaahagcebbfbhehcai..",
        "ikichcjjifjjgchdgaihgdbiiagcjgfebgeejghd..",
        "dldggcgigdafbfacafacfajlhfaggbbfihhghgcdg.",
        "ilifajjjgllligcgacjahhgcjdgccikklajeehcai.",
        "hddcgjciagaiicchcaahaagcigcgfadaggacbhhda.",
        "dkahggffhjbebjccjbhdldihhjcacjbbbffbgacgd.",
        "dldcgfgbffcgggcalifilkigadiggaaghfjhhacila",
        "gkahccchjjbbjcihbbhiaadhcjfaigfffccfcagal.",
        "addcgbfaiiddacigadcfaahgiigigaldiiighagll.",
        "iddfajbhadldahhgafjiccgcjigchadlldachagll.",
        "iliccccchihebcghhficfajlcjahafjhiagigdcki.",
        "hlaghhebijbjgjfcgcafgdbigihgbccjfagfhdck..",
        ".igijgegbfjbefdghgahaagicfaagbbfhfgfgcil..",
        "...achcccefbcllhhfachcagjabllijfffhgacld..",
        "...ggjgchfiidlhegbagbhchfhfjkliichhachl...",
        "....gahchcfciaefjjicbhjdcecehidjfhhghli...",
        "....cgfghjgdcfjjehajbfbidebjbafibbgccd....",
        ".....aafacghicfhjiijefeilcjjfaejcghhl.....",
        "......dihihhihjhiadfffjadahebcbbgcgda.....",
        "......alcgigaacdclgghfhgibgfccfgccai......",
        ".......algcidiicclciffgfcfbhgigcfdi.......",
        ".........llhgiachacaccijjcjhgchgdi........",
        "..........lkicgiiaagiigccgahcfdi..........",
        "...........ilkagcggaiiagchccdia...........",
        ".............ilkdlgacgcaiidaa.............",
        "................ddllllldii................");

    /// <summary>Otwarty medalion ze świecącym środkiem.</summary>
    public static readonly string Open = Build(
        new[] { "011", "899", "566", "DFE", "122", "677", "ABB", "344", "455", "111", "788", "233" },
        "........................................kglbilhebikg..........",
        ".........................................bbkbbbkkfg...........",
        ".........................................kggbbbkggk...........",
        ".........................................bilecbellg...........",
        ".........................................kceecbeeeg...........",
        ".........................................cbihfghhbb...........",
        "..........................................fbbbgbbk............",
        ".............................................bb...............",
        "............................................kggk..............",
        "...........gkcffffcik....................kccffffcif...........",
        ".........gbbkkkffccffcf................fcffkkffkffffck........",
        ".......gbbkccciihhiciiccf............bffffccccccccffkff.......",
        "......bfkfiheaajehihehhicf..........bbffcciheaajliccffkc......",
        ".....bffceaajaajaajehllihcc........bbffchjaajaajaajlccfkc.....",
        "....bcfhajaajajaajaaahheihcc......bbfcceaajajaajaajaaicfkc....",
        "...bckljajjajaeajjaajalhliic.....kkfccajaajajaajajaajalcfkf...",
        "..bkkhajaajjjjjjejjeaaahlhhch....fkfcaaajajaajajajaaaaahcffk..",
        "..gfcjaajaeejejejeejjjjaijilc...fkfcjjaaaaajajajaaajaajjcfkc..",
        ".bbkeajaejeejleeeleeejaaehlhch..ckchaajaaaajajajjajaajaaecffk.",
        ".bfcjajjjeehihllllllejaajijihikffkcjaaaajajlbgdgijaajaaajicfi.",
        ".bfljjajelcilhihlhlleeejaleiefgkkfiajjaaajcddddddbjjaajjalcfc.",
        ".bfjaaejlillllhchhhllejaajhhlcggkfhaaaajjlddddddddfajjaaaacff.",
        "bkcejajeileellhhclleejjjjjiehcbgbcejaaaaabdddddddddjaaajjjicff",
        "kbcjjjeeclehclhhchlllejaaahaiiggkcaajjjjjgdddddddddhjjjaaaicff",
        "bgfjaajeileikhhhchlejjaaaahahiggkcaaaaaajddddddddddiaaaaaaickk",
        "bkcjjjeeileelhhicleleeejjjhehibbkcejjjjaagdddddddddljjjjjjickb",
        ".bcjaajehhlllhicihleejjaaahelcggkclaaaaajcddddddddgjjaaaaaccbg",
        ".gcjjjjjeiihhicfhhellejaaelhefgbkciaaajaajgdddddddlaajjaaecfg.",
        ".bfljaaejlhicccihhheejjjjieilkbkfccjjaaajaekddddglajaaaajickb.",
        ".ffcjaeajelehhhihhllejaaaijiic..cfclaaajaajjeicejaaaajaaacfkb.",
        "..kfljaaejejlllhhheeeejaheiefc..ikfcajjaajajajjajaaaaajahcfk..",
        "..kffeajjjejeeelleljjajeiehic...ccfchjaajaajajajaaajaaaecfkf..",
        "...bfijjajjjjjeeejjejajijilff....ikfclajaajaajajajaajajcckc...",
        "....bfieajaajjejjjaajeceilfc......fkfchjaajaaaajaajaaeccfff...",
        "....bkfcljaajajjajjalceclkc........kkfcijjjajaajaajahcfkff....",
        ".....bkfcilajaajaalihhfikc..........kkfccieajaajajhccfkff.....",
        "......bkckccihhhhilhchfkc............kkffccciiiicccffkcf......",
        "........kccfciiihihifkff..............bkkkfcccccffffci........",
        "..........kccccfffkbfk..................bkbkkkkfffii..........",
        ".............kfkbbb........................gbkkkk.............");

    /// <summary>Medalion wiszący na łańcuszku.</summary>
    public static readonly string Worn = Build(
        new[] { "CCD", "789", "ABB", "EEF", "556", "9AB", "DDE", "89A", "BCC", "677" },
        "......gaa............................gag......",
        "......gaag..........................dgaa......",
        "......ga.i..........................d.ad......",
        ".......g..a........................d..d.......",
        ".......a.ag........................gi.d.......",
        "........gag........................gag........",
        ".........agd......................aig.........",
        "..........da......................ag..........",
        "..........dagg..................dgaa..........",
        "...........ggg..................dad...........",
        "...........d..d................d..d...........",
        "...........gg.d................a.dd...........",
        "............dgd................gad............",
        ".............ddg..............aga.............",
        "..............gag............agg..............",
        "...............ggg..........dag...............",
        "...............gg.d........d.gd...............",
        "...............d..d........d..d...............",
        "................d..g......d..d................",
        ".................dgg......gad.................",
        "..................ggd....ggg..................",
        "...................gig..aag...................",
        "....................ggdgad....................",
        "....................aigaaa....................",
        "....................i.da.g....................",
        "....................iaaaai....................",
        "......................ai......................",
        "....................aaiiia....................",
        "..................dicfffhfcg..................",
        ".................daijjbbjefci.................",
        "................aahjfijjfbebfc................",
        "...............aibfhjajefebjefa...............",
        "..............acifaabcfhhehhhccg..............",
        "..............ifhbbcciccicfejeha..............",
        ".............dcffibhcfhffihjcbbc..............",
        ".............gfhfffchfccchiifbbc..............",
        ".............gfcjjbhihggfcfbbbfid.............",
        ".............gcbfiiccfccffigacfa..............",
        ".............gchhcebffhhccbbicig..............",
        "..............chfjeihfccccijbhid..............",
        "..............ihchacjhbbbjiibccd..............",
        "...............ihhchjcejaebbbha...............",
        "................aiihiabhifbhfi................",
        ".................giaffccbjcci.................",
        "..................daaiiicfca..................",
        "....................dddgaa....................",
        "..............................................");

    private static string Build(string[] palette, params string[] rows)
    {
        StringBuilder text = new();
        foreach (string row in rows)
        {
            char previous = '\0';
            foreach (char cell in row)
            {
                // Znacznik koloru dajemy tylko przy zmianie, żeby hint był jak najkrótszy.
                if (cell != previous)
                    text.Append("<color=#").Append(cell == '.' ? "0000" : palette[cell - 'a']).Append('>');

                text.Append('█');
                previous = cell;
            }

            text.Append('\n');
        }

        return text.Append("<color=#FFF>").ToString();
    }
}
