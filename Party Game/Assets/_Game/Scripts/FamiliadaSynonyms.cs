using System.Collections.Generic;

namespace PartyGame
{
    /// <summary>
    /// Words that mean the same in Familiada answers, in any combination ("dać w mordę" = "dać w ryj").
    /// Each entry is the beginning of a word, so endings do not matter; "=" at the front means the exact word.
    /// </summary>
    public static class FamiliadaSynonyms
    {
        static readonly string[] groups =
        {
            "kutas chuj penis fiut =pała =pałę =pały prąci człon wacek ptaszek =pyta =pytę przyrodzeni",
            "gówn gówien =kupa =kupę =kupy =kał =kału kloc stolec odchod",
            "=sra =srać =sram srani wysra nasra zesra posra defek wypróżn",
            "ryj mord twarz gęb =japa =japę =japy pysk facjat",
            "wali trzep =bije =bić =biją bici szarpi",
            "masturb onan brandzl fapa =fap",
            "=drze =drzeć darci krzyk krzycz wrzeszcz wrzask wydzier ryczy",
            "dziewczyn samic =laska =laski =laskę kobiet pann =baba =babka loszk niewiast",
            "chla schla nachl =pije =pić pici pijań pijac =piją =pijemy napić napij wypij wypić upić upij najeb nawal zachla",
            "alkohol wódk =wóda =wódę =wódy piw browar gorzał =wino =wina bimb",
            "duż wielk ogromn potężn olbrzym gigant",
            "=mały =mała =małe =małego =małą malut maleń krótk drobn mikr malusi",
            "pieniąd pieniąż =kasa =kasę =kasy hajs forsa forsę szmal gotówk =siano =flota",
            "kłopot problem tarapat",
            "brzydk brzydal szpetn paskudn ohydn obleśn",
            "gej homo pedał pedzi =ciota =ciotą",
            "=mama =mamy =mamę mamus =mamie matk mateczk matul =stara =starej",
            "ojciec ojca =tata =tato tatu =stary =starego =ojcem",
            "kaza =każe nakaz rozkaz poleci zmusi",
            "bałagan syf burdel chlew brud nieporząd bajzel",
            "umy =myje =myć =mył wymy",
            "ręk ręc dłoń dłoni",
            "ścią ścię ścin obcią obcin obcię ogol zgol goleni goli",
            "ciesz radu radoś radow święt szczęśliw uśmiech eufor",
            "muzyk piosen utwór utwor =nuta =nuty =nutę kawał",
            "program aplikac =apka =apkę =apki =soft softwar oprogram",
            "słuchawk airpod earpod pchełk",
            "wiadr kubeł kubł",
            "trening trenow potren siłown =siłka =siłkę ćwicz =gym",
            "pogodz zgod przepr przebacz wybacz pojedn",
            "zakol łysi łysy łysa łyse łysina",
            "inteligen mądr bystr rozum mózg",
            "opłat podat haracz czynsz mandat prowizj",
            "bilet wejściów karnet",
            "sperm nasien kremow",
            "czarn czerń czerni ciemn",
            "brąz sraczk",
            "narzek marudz jęcz biadol obgad krytyk hejt",
            "siatkówk =siatka =siatkę =siata volley wolej",
            "fart fuks szczęści =szczęście farci",
            "spierdal wypierdal spadaj =wypad",
            "gratul braw",
            "rower bicykl jednoślad",
            "dild wibrator",
            "gał =loda =lodzik =lodzika lodz obciąg",
            "zatyczk stoper kork",
            "patycz wacik",
            "palec palc paluch",
            "tańcz tańc zatańcz zatańc potańcz",
            "swędz swędzi drapi",
            "kurew kurest kurestw",
            "toler akcept",
            "=długi =dług =długów =długach zadłuż pożycz kredyt",
            "ciąż ciężarn",
            "pierdol pierdziel",
            "stwor potwor potwór stwór",
            "lidl biedronk =kaufland =auchan market",
            "bieg biega maraton sprint",
            "dawn kiedyś niegdyś",
        };

        // Words that say little on their own ("przychodzi dziewczyna", "iść na piwo"); skipped when there is anything else
        const string weak = "odwiedz przychodz przyjeżdż przyjdz przyjedz przyjdź wpad wpaś =iść =idzie =pójść =pójdzie =idę";

        static List<(string stem, bool exact, int group)> stems;

        static List<(string stem, bool exact, int group)> Stems
        {
            get
            {
                if (stems != null) return stems;
                stems = new List<(string, bool, int)>();
                for (int g = 0; g < groups.Length; g++) Add(groups[g], g);
                Add(weak, WeakGroup);
                // Longest first, so a more specific beginning wins
                stems.Sort((a, b) => b.stem.Length.CompareTo(a.stem.Length));
                return stems;
            }
        }

        const int WeakGroup = 1000;
        static readonly Dictionary<string, int> known = new();

        static void Add(string words, int group)
        {
            foreach (var word in words.Split(' '))
            {
                bool exact = word[0] == '=';
                stems.Add((AnswerMatcher.Fold(exact ? word.Substring(1) : word).Trim(), exact, group));
                // Typed without accents "ó" becomes "o" (gotowka); not for exact words, "wódę" would turn into "wodę"
                if (!exact && word.Contains('ó')) stems.Add((AnswerMatcher.Fold(word.Replace('ó', 'o')).Trim(), false, group));
            }
        }

        public static bool IsWeak(string folded) => GroupOf(folded) == WeakGroup;

        /// <summary>Group of a word already folded with AnswerMatcher.Fold, or -1.</summary>
        public static int GroupOf(string folded)
        {
            if (known.TryGetValue(folded, out int found)) return found;
            found = -1;
            foreach (var (stem, exact, group) in Stems)
                if (exact ? folded == stem : folded.StartsWith(stem, System.StringComparison.Ordinal)) { found = group; break; }
            return known[folded] = found;
        }
    }
}
