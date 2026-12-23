namespace Compiere.Util;

/// <summary>
/// Croatian number tables for <c>AmtInWords_HR</c> (generated from the Java source).
/// </summary>
public partial class AmtInWords_HR
{
    private static readonly Dictionary<int, string> brojevi = new()
    {
        [-1] = "jedna",
        [-2] = "dvije",
        [0] = "nula",
        [1] = "jedan",
        [2] = "dva",
        [3] = "tri",
        [4] = "četiri",
        [5] = "pet",
        [6] = "šest",
        [7] = "sedam",
        [8] = "osam",
        [9] = "devet",
        [10] = "deset",
        [11] = "jedanaest",
        [12] = "dvanaest",
        [13] = "trinaest",
        [14] = "četrnaest",
        [15] = "petnaest",
        [16] = "šesnaest",
        [17] = "sedamnaest",
        [18] = "osamnaest",
        [19] = "devetnaest",
        [20] = "dvadeset",
        [30] = "trideset",
        [40] = "četrdeset",
        [50] = "pedeset",
        [60] = "šezdeset",
        [70] = "sedamdeset",
        [80] = "osamdeset",
        [90] = "devedeset",
        [100] = "sto",
        [200] = "dvjesto",
        [300] = "tristo",
        [400] = "četristo",
        [500] = "petsto",
        [600] = "šesto",
        [700] = "sedamsto",
        [800] = "osamsto",
        [900] = "devetsto",
    };

    private static readonly Dictionary<int, string> potencije = new()
    {
        [3] = "tisuća",
        [6] = "milijun",
        [9] = "milijarda",
        [12] = "bilijun",
        [15] = "bilijarda",
        [18] = "trilijun",
        [21] = "trilijarda",
        [24] = "kvatrilijun",
        [27] = "kvatrilijarda",
        [30] = "kvintilijun",
        [33] = "kvintilijarda",
        [36] = "sekstilijun",
        [39] = "sekstilijarda",
        [42] = "septilijun",
        [45] = "septilijarda",
        [48] = "oktilijun",
        [51] = "oktilijarda",
        [54] = "nonilijun",
        [57] = "nonilijarda",
        [60] = "decilijun",
        [63] = "decilijarda",
        [66] = "undecilijun",
        [69] = "undecilijarda",
        [72] = "duodecilijun",
        [75] = "duodecilijarda",
        [78] = "tridecilijun",
        [81] = "tridecilijarda",
        [84] = "kvatridecilijun",
        [87] = "kvatridecilijarda",
        [90] = "kvindecilijun",
        [93] = "kvindecilijarda",
        [96] = "seksdecilijun",
        [99] = "seksdecilijarda",
        [100] = "googol",
    };

    private static readonly string[][] nominativi =
    [
        ["da", "a", "a", "e", "i"],
        ["a", "u", "a", "e", "a"],
        ["n", "n", "n", "na", "na"],
    ];
}