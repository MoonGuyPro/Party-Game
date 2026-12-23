using System;

namespace PartyGame
{
    [Serializable]
    public class FamiliadaAnswer
    {
        public string text;
        [UnityEngine.Tooltip("Other ways to say the same thing that also count.")]
        public string[] also = { };
    }

    [Serializable]
    public class FamiliadaQuestion
    {
        public string question;
        public FamiliadaAnswer[] answers = { };
    }

    /// <summary>Default questions; edited later in the GameConfig inspector.</summary>
    public static class FamiliadaQuestions
    {
        static FamiliadaQuestion Q(string question, params FamiliadaAnswer[] answers) => new() { question = question, answers = answers };
        static FamiliadaAnswer A(string text, params string[] also) => new() { text = text, also = also };

        public static FamiliadaQuestion[] Default() => new[]
        {
            Q("Co zawodnik najczęściej robi po wygranej walce?",
                A("Wali konia", "walenie konia", "trzepie konia", "bije konia", "masturbuje się", "masturbacja", "onanizuje się", "robi sobie dobrze", "zaspokaja się", "konia wali"),
                A("Drze japę do kamery", "drze japę", "drze ryja", "drze się do kamery", "krzyczy do kamery", "krzyczy", "wrzeszczy", "wydziera się", "ryczy do kamery", "pajacuje do kamery", "gada do kamery"),
                A("Dziękuje rodzinie, trenerowi, wujkowi i sąsiadowi za spełnienie marzeń", "dziękuje", "podziękowania", "dziękuje rodzinie", "dziękuje trenerowi", "dziękuje wszystkim", "dziękuje rodzicom", "dziękuje sponsorom", "dziękuje kibicom", "podziękowania dla rodziny", "dedykuje wygraną rodzinie"),
                A("Sra do wiadra", "sra", "sranie", "idzie się wysrać", "robi kupę", "wiadro", "idzie do kibla", "idzie się załatwić", "załatwia się", "robi kupę do wiadra"),
                A("Cieszy się z wygranej", "cieszy się", "raduje się", "świętuje", "skacze z radości", "jest szczęśliwy", "skacze", "podnosi ręce", "robi salto", "wygłupia się")),

            Q("Najlepszy sposób na rozwiązanie konfliktu",
                A("Dać sobie po ryju", "dać po ryju", "pobić się", "bójka", "bić się", "walka", "napierdalać się", "dać sobie po mordzie", "solówka", "wpierdol", "dać sobie w mordę", "nakurwiać się", "naparzać się", "ustawka", "obić sobie ryje", "pojedynek", "przemoc", "dać w pizdę", "walnąć się"),
                A("Najebać się razem", "najebać się", "napić się", "napić się razem", "upić się", "wypić razem", "wódka", "piwo", "alkohol", "chlanie", "iść na piwo", "iść na wódkę", "pójść się napić", "wypić flaszkę", "flaszka", "impreza"),
                A("Ojebać sobie gałę nawzajem", "ojebać gałę", "zrobić gałę", "zrobić sobie loda", "obciągnąć sobie", "lodzik", "gała", "seks oralny", "zrobić sobie laskę", "possać sobie", "wyruchać się", "seks"),
                A("Pójść na trening", "trening", "iść na siłownię", "siłownia", "potrenować", "iść na siłkę", "ćwiczyć razem", "iść poćwiczyć", "sparing", "boks"),
                A("Pogodzić się", "zgoda", "przeprosić się", "przeprosiny", "podać sobie rękę", "porozumieć się", "dogadać się", "podać rękę", "przytulić się", "rozejm")),

            Q("Co możesz włożyć do ucha i mieć z tego korzyść?",
                A("Słuchawki", "słuchawka", "airpodsy", "pchełki", "słuchawki bezprzewodowe", "słuchaweczki"),
                A("Patyczek do czyszczenia", "patyczek", "patyczki higieniczne", "patyczek do uszu", "wacik", "patyk do uszu", "pałeczka do uszu", "waciki"),
                A("Zatyczki", "stopery", "korki do uszu", "zatyczki do uszu", "korki", "coś do spania", "zatyczki przeciw hałasowi"),
                A("Aparat słuchowy", "aparat", "aparat dla głuchych", "urządzenie dla głuchych", "aparat dla niesłyszących", "implant słuchowy"),
                A("Palec", "palca", "paluch", "mały palec", "palec wskazujący")),

            Q("Co można pobrać?",
                A("Krew", "krwi", "próbka krwi", "próbkę", "wymaz", "mocz do badania", "osocze"),
                A("Opłatę", "opłata", "pieniądze", "kasa", "hajs", "podatek", "haracz", "należność", "kaucja", "składka", "wypłata", "zapłata"),
                A("Program/aplikację", "program", "aplikacja", "apka", "gra", "plik", "grę", "pliki", "aplikację na telefon", "sterowniki", "torrent"),
                A("Bilet", "bilety", "bilet na autobus", "numerek"),
                A("Muzykę", "muzyka", "piosenka", "mp3", "utwór", "mp trójkę", "album", "film")),

            Q("Cecha prawdziwego mężczyzny",
                A("Mały kutas", "mały chuj", "mały penis", "mały fiut", "krótki kutas", "mała pała", "nieduży kutas", "mikropenis", "mały siurek"),
                A("Duży kutas", "duży chuj", "duży penis", "duży fiut", "wielki kutas", "wielki chuj", "długi kutas", "duża pała", "konkretny kutas", "dwadzieścia centymetrów", "duży sprzęt", "duży siurek"),
                A("Paradoksalnie to…", "paradoksalnie", "paradoks"),
                A("Inteligencja", "inteligentny", "mądrość", "mądry", "spryt", "iq", "ma mózg"),
                A("+40 cm w łapie", "40 w łapie", "40 cm w bicku", "duża łapa", "duży biceps", "wielka łapa", "biceps", "bicek", "czterdzieści w łapie", "czterdziestka w łapie", "duże bicepsy", "duże mięśnie", "mięśnie", "umięśniony", "siła"),
                A("100 na klatę", "sto na klatę", "setka na klatę", "100 kg na klatę", "klata", "sto kilo na klatę", "stówa na klatę", "wyciska setkę", "wyciskanie", "duża klata"),
                A("Odpowiedzialność", "odpowiedzialny", "dojrzałość", "można na nim polegać", "zaradność"),
                A("Zakola", "łysina", "łysy", "zakole", "brak włosów", "łysienie"),
                A("Chlanie piwska przy każdej możliwej okazji", "chlanie piwska", "chlanie", "picie piwa", "piwo", "pije piwo", "alkoholizm", "chlanie przy każdej okazji", "piwko", "pije alkohol", "lubi piwo", "picie przy każdej okazji", "chleje", "mięsień piwny")),

            Q("Gdybyś mógł otrzymać za darmo czapkę, to w jakim kolorze chciałbyś, żeby była?",
                A("Za darmo to byś w ryj nie dostał", "za darmo to w ryj", "w ryj byś nie dostał", "za darmo to można w ryj dostać", "nic nie ma za darmo", "chuja nie za darmo", "za darmo to w mordę", "za darmo umarło", "nie ma nic za darmo"),
                A("Spermy", "sperma", "kolor spermy", "biała", "biały", "kremowa", "mleczna", "śnieżnobiała"),
                A("Czarna", "czarny", "czerń", "w kolorze czarnym", "czarniutka", "ciemna"),
                A("Gówna", "gówno", "kolor gówna", "brązowa", "brązowy", "gówniana", "sraczkowaty", "kupy", "kasztanowa", "srakowata")),

            Q("Twardy jak…?",
                A("Saker przed kontuzją", "saker", "saker przed złamaniem", "saker zanim się połamał"),
                A("Chuj", "kutas", "penis", "pała", "fiut", "wacek", "pała po viagrze", "mój chuj"),
                A("Skurwysyn", "skurwiel", "skurwol", "sukinsyn", "skurczybyk"),
                A("Twój stary", "stary", "twój ojciec", "ojciec", "tata", "ojciec twój"),
                A("Gówno", "kupa", "klocek", "stolec", "gówno po zatwardzeniu", "zatwardzenie")),

            Q("Sport, w którym Polacy radzą sobie świetnie",
                A("Chlanie", "picie", "picie wódki", "alkohol", "picie alkoholu", "chlanie wódy", "picie na umór", "picie na czas", "picie piwa", "najebanie się", "walenie wódy"),
                A("Siatkówka", "siatka", "siata", "volleyball", "gra w siatkówkę"),
                A("Narzekanie na innych", "narzekanie", "marudzenie", "obgadywanie", "obgadywanie innych", "plotkowanie", "krytykowanie innych", "wkurwianie się na innych", "hejtowanie"),
                A("Zawody długości kija w dupie", "kij w dupie", "długość kija w dupie", "kto ma dłuższy kij w dupie", "kije w dupie", "sztywniactwo"),
                A("Bieg po Lidlu", "bieganie po lidlu", "lidl", "bieg po promocje", "biedronka", "wyścig po lidlu", "wyścigi w lidlu", "promocja w lidlu", "walka o promocje", "zakupy w lidlu")),

            Q("Typowy tekst wujka na weselu",
                A("Ze mną się nie napijesz?", "nie napijesz się", "napij się", "z wujkiem się nie napijesz", "ze mną nie wypijesz", "co ze mną nie wypijesz", "z wujem się nie napijesz", "pij pij", "polej", "wypijmy"),
                A("Ale bym ją…", "ale bym ją ruchał", "ale bym ją wyruchał", "ruchałbym", "wyruchałbym", "bym ją", "ale dupa", "ale bym ją brał", "ale bym ją przeleciał", "ale bym ją zapiął", "niezła dupa"),
                A("Kiedyś to było", "za moich czasów", "kiedyś było lepiej", "dawniej to było", "dawniej było lepiej", "za komuny było lepiej", "kiedyś to były czasy", "za komuny"),
                A("Z wujem nie zatańczysz?", "z wujkiem nie zatańczysz", "zatańcz z wujkiem", "zatańczysz", "chodź zatańczyć", "chodź na parkiet", "zatańczymy", "zatańcz ze mną", "chodź tańczyć"),
                A("Chluśniem, bo uśniem", "chluśniem", "no to chlup", "no to po jednym", "chlup w ten głupi dziób", "no to siup", "na drugą nóżkę", "no to po maluchu", "zdrówko", "na zdrowie")),

            Q("Co mówimy, gdy przegramy?",
                A("Kurwa", "kurwa mać", "o kurwa", "kurwa jebana", "no kurwa", "kurde"),
                A("Gratuluję, ale chuj ci w dupę", "chuj ci w dupę", "gratuluję", "gratulacje", "brawo ale chuj ci w dupę", "pierdol się ale gratulacje", "gg", "gratki", "dobra gra"),
                A("Ja pierdolę", "pierdolę", "o ja pierdolę", "ja pierdziele", "ja jebie", "o ja jebie", "pierdolę to", "jebać to"),
                A("Ale fart, kurwa", "ale fart", "fart", "fuks", "miał szczęście", "farciarz", "farta miałeś", "ale miałeś szczęście", "ale masz farta", "przypadek"),
                A("Spierdalaj", "wypierdalaj", "spadaj", "wypierdalaj stąd", "spieprzaj", "odpierdol się", "goń się")),

            Q("Co można stworzyć?",
                A("Zasady gry, których nie zrozumie Owca", "zasady gry", "zasady", "grę", "reguły gry", "instrukcja do gry", "instrukcja gry", "skomplikowane zasady", "gra planszowa"),
                A("Stworzenie", "stwór", "potwór", "potworka", "kreatura", "bestia", "istota", "mutant"),
                A("Legendę WK", "legenda", "legendę", "legenda wk", "wk", "warszawski koks", "mit"),
                A("Rower z dildosem zamiast siodełka", "rower z dildo", "rower", "rower z dildosem", "dildo zamiast siodełka", "rower z wibratorem", "rower z kutasem zamiast siodełka", "rower z chujem"),
                A("Gówno", "kupa", "kloc", "klocek", "kał", "gówno z dupy")),

            Q("Czego nie powinno się robić na transmisji na żywo? (po live Łatwogang)",
                A("Tolerować kurestwa", "tolerować kurestwo", "tolerowanie kurestwa", "kurestwo", "akceptować kurestwo", "akceptować kurewstwo", "pozwalać na kurestwo"),
                A("Walić konia", "walenie konia", "trzepać konia", "masturbować się", "masturbacja", "bić konia", "robić sobie dobrze", "bawić się kutasem"),
                A("Deklarować ścięcia włosów na 142 miliony", "ściąć włosy", "ścięcie włosów", "ogolić się na łyso", "golić głowę", "obiecać ścięcie włosów", "golić się na łyso", "obiecać że zetnę włosy", "zgolić włosy", "ścinać się na łyso", "deklarować golenia głowy"),
                A("Zapraszać dresscode", "dresscode", "dress code", "zaprosić dresscode", "dresskod", "zapraszać dresskoda", "gościć dresscode"),
                A("Srać", "sranie", "wysrać się", "robić kupę", "zesrać się", "robić gówno", "iść do kibla", "załatwiać się", "sranie na wizji")),

            Q("W co można wpaść?",
                A("W gówno", "gówno", "w kupę", "w psie gówno", "w kał", "w łajno", "w szambo"),
                A("W kłopoty", "kłopoty", "problemy", "tarapaty", "w bagno", "w problemy", "w opały", "w kabałę", "w złe towarzystwo"),
                A("W ciążę", "ciąża", "zajść w ciążę", "w ciążę z kimś", "brzuch"),
                A("Kto pod kim dołki kopie, ten sam w nie wpada", "kto pod kim dołki kopie", "dołek", "w dołek", "dół", "dziura", "w dziurę", "własne sidła", "w rów", "w pułapkę", "w sidła", "w studnię", "w przepaść", "w dołki"),
                A("W długi", "długi", "dług", "zadłużenie", "w pożyczki", "w kredyt", "w zadłużenie", "w spiralę długów")),

            Q("O czym myślisz podczas wizyty u fryzjera?",
                A("Walenie konia", "walić konia", "trzepanie konia", "masturbacja", "waleniu konia", "o waleniu konia", "że bym zwalił konia", "o seksie z fryzjerką", "ruchanie"),
                A("Ciekawe, czy umył ręce po sraniu", "czy umył ręce", "umył ręce", "brudne ręce", "czy myje ręce", "czy mył ręce", "czy ma czyste ręce", "czy umył łapy", "umył ręce po kiblu", "higiena"),
                A("Ale jestem kurwa brzydki", "jestem brzydki", "ale jestem brzydki", "brzydki", "jaki jestem brzydki", "ale mam brzydki ryj", "jaki ja jestem brzydki", "ale mam krzywy ryj", "ale jestem paskudny", "że jestem brzydki", "wyglądam jak gówno"),
                A("Ale mnie swędzi ryj", "swędzi mnie ryj", "swędzi", "swędzi mnie nos", "swędzi mnie twarz", "swędzenie", "swędzi mnie morda", "swędzą mnie włosy", "chce się podrapać", "podrapać się", "drapie mnie"),
                A("Ciekawe, czy jest gejem", "czy jest gejem", "gej", "czy to gej", "czy jest pedałem", "czy lubi chłopców", "czy jest homo", "czy woli facetów", "że fryzjer to gej")),

            Q("Z jakiej okazji sprzątasz swój pokój?",
                A("Paradoksalnie głównie dieta", "dieta", "paradoksalnie dieta", "paradoksalnie", "odchudzanie", "bo dieta"),
                A("Ma mnie odwiedzić samica", "samica", "przychodzi dziewczyna", "dziewczyna", "laska przychodzi", "randka", "dupa przychodzi", "przyjeżdża laska", "przyjdzie dziewczyna", "dziewczyna przyjeżdża", "wizyta dziewczyny", "będzie ruchanie", "ruchanie", "przychodzi kobieta", "odwiedza mnie laska"),
                A("Kiedy zostało już tylko nasrać na środku", "nasrać na środku", "można tylko nasrać na środku", "jak jest taki syf że można tylko nasrać", "tylko nasrać", "brakuje tylko gówna na środku"),
                A("Mama mi kazała", "mama kazała", "mama", "matka kazała", "starzy kazali", "stara kazała", "bo matka się drze", "stary kazał", "rodzice kazali", "rodzice", "mama każe"),
                A("Bałaganu", "bałagan", "syf", "jest brudno", "burdel", "brud", "jest bałagan", "jest syf", "bo jest syf", "jak jest brudno", "kurz", "śmierdzi")),
        };
    }
}
