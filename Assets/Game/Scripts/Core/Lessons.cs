namespace CompressionFactory
{
    public enum StageKind { Rle, Count, Tree, Codes }

    // Instrukcja stanowiska: czego uczy dany etap i jak się go obsługuje.
    public class Lesson
    {
        public string Algorithm;
        public string Step;
        public string Name;
        public string Title;
        public string[] Body;
        // Tokeny rozdzielone spacją: "AAB" = klocki, "A:3" = klocek z wartością, "->" = strzałka, "+" = znak, reszta = wyświetlacz.
        public string Example;
        public string Controls;

        public string Tag => string.IsNullOrEmpty(Step) ? Algorithm : $"{Algorithm} - {Step}";
        public string Banner => $"{Algorithm} - {Name}";

        public static Lesson For(StageKind kind)
        {
            switch (kind)
            {
                case StageKind.Rle:
                    return new Lesson
                    {
                        Algorithm = "RLE",
                        Name = "SERIE",
                        Title = "Kodowanie długości serii",
                        Body = new[]
                        {
                            "Seria to kilka takich samych klocków pod rząd.",
                            "RLE zapisuje serię jako liczbę i symbol: zamiast AAAA piszemy 4A. Pojedynczy klocek zostaje samą literą.",
                            "Metoda opłaca się, gdy w danych są długie serie.",
                        },
                        Example = "AAAABBC -> 4A2BC",
                        Controls = "Podaj długość serii na początku taśmy: klawisze 1-9.",
                    };
                case StageKind.Count:
                    return new Lesson
                    {
                        Algorithm = "HUFFMAN",
                        Step = "KROK 1 Z 3",
                        Name = "ZLICZANIE",
                        Title = "Ile razy występuje każdy symbol?",
                        Body = new[]
                        {
                            "Kod Huffmana daje częstym symbolom krótkie kody, a rzadkim długie.",
                            "Najpierw trzeba policzyć, ile razy pojawia się każdy symbol. Kolejność klocków nie ma tu znaczenia.",
                        },
                        Example = "ABACA -> A:3 B:1 C:1",
                        Controls = "Gdy klocek jest pod chwytakiem, wybierz jego pojemnik: klawisz z numerem lub kliknięcie.",
                    };
                case StageKind.Tree:
                    return new Lesson
                    {
                        Algorithm = "HUFFMAN",
                        Step = "KROK 2 Z 3",
                        Name = "DRZEWO",
                        Title = "Budowa drzewa",
                        Body = new[]
                        {
                            "Liczby z zliczania to wagi paczek.",
                            "Zawsze łącz dwie najlżejsze paczki w nową, o wadze równej ich sumie. Powtarzaj, aż zostanie jedna.",
                            "Rzadkie symbole trafiają najgłębiej w drzewo, więc dostaną najdłuższe kody.",
                        },
                        Example = "B:1 + C:1 -> 2",
                        Controls = "Kliknij dwie paczki, potem POŁĄCZ lub Enter. Ponowne kliknięcie odznacza paczkę.",
                    };
                default:
                    return new Lesson
                    {
                        Algorithm = "HUFFMAN",
                        Step = "KROK 3 Z 3",
                        Name = "KODY",
                        Title = "Odczytanie kodów",
                        Body = new[]
                        {
                            "Kod symbolu to droga od szczytu drzewa do jego klocka: lewy tor to 0, prawy to 1.",
                            "Częsty symbol leży płytko, więc ma krótki kod.",
                            "Żaden kod nie jest początkiem innego, dlatego zapis da się odczytać bez separatorów.",
                        },
                        Example = "A:0 B:10 C:11",
                        Controls = "Wybierz tor: 0 / 1, strzałki lub kliknięcie toru.",
                    };
            }
        }
    }
}
