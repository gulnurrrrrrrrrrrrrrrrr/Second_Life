using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecondLife.UI
{
    internal static class Words
    {
        private static readonly Dictionary<string, (string ru, string kz)> Entries = new()
        {
            ["Play"] = ("Играть", "Ойнау"), ["Settings"] = ("Настройки", "Баптаулар"), ["Quit"] = ("Выйти", "Шығу"),
            ["Font: LazyFox"] = ("Шрифт LazyFox", "LazyFox қарпі"),
            ["Restore the old house,\none room at a time."] = ("Верни уют старому дому,\nкомната за комнатой.", "Ескі үйдің әр бөлмесін\nқайта жайлы ет."),
            ["Music volume"] = ("Музыка", "Музыка"), ["Sound effects volume"] = ("Звуковые эффекты", "Дыбыс әсерлері"),
            ["Reset Progress"] = ("Сбросить прогресс", "Нәтижені өшіру"), ["Back"] = ("Назад", "Артқа"),
            ["Privacy Policy"] = ("Конфиденциальность", "Құпиялық саясаты"), ["Ad privacy"] = ("Настройки рекламы", "Жарнама баптаулары"),
            ["Paused"] = ("Пауза", "Үзіліс"), ["Resume"] = ("Продолжить", "Жалғастыру"),
            ["Main Menu"] = ("Главное меню", "Бас мәзір"), ["<  Main Menu"] = ("< В меню", "< Мәзірге"),
            ["Choose a room"] = ("Выбери комнату", "Бөлмені таңда"),
            ["Select a room to see what needs repairing."] = ("Выбери комнату, чтобы начать ремонт.", "Жөндеуді бастау үшін бөлмені таңда."),
            ["Move in"] = ("Заселиться", "Қоныстану"), ["Return"] = ("Вернуться", "Қайту"), ["Welcome home!"] = ("С новосельем!", "Қоныс құтты болсын!"),
            ["Living Room"] = ("Гостиная", "Қонақ бөлме"), ["Bedroom"] = ("Спальня", "Жатын бөлме"), ["Kitchen"] = ("Кухня", "Асүй"), ["Bathroom"] = ("Ванная", "Жуынатын бөлме"),
            ["Sofa"] = ("Диван", "Диван"), ["Bookshelf"] = ("Книжный шкаф", "Кітап сөресі"), ["TV Stand"] = ("Тумба под ТВ", "Теледидар тұғыры"), ["Floor Lamp"] = ("Торшер", "Еден шамы"),
            ["Bathtub"] = ("Ванна", "Ванна"), ["Sink & Mirror"] = ("Раковина и зеркало", "Қолжуғыш пен айна"), ["Toilet"] = ("Унитаз", "Унитаз"), ["Washing Machine"] = ("Стиральная машина", "Кір жуғыш машина"),
            ["Stove"] = ("Плита", "Пеш"), ["Fridge"] = ("Холодильник", "Тоңазытқыш"), ["Cabinets & Sink"] = ("Шкафы и мойка", "Шкафтар мен раковина"), ["Table"] = ("Стол", "Үстел"),
            ["Bed"] = ("Кровать", "Кереует"), ["Wardrobe"] = ("Шкаф", "Киім шкафы"), ["Nightstand"] = ("Тумбочка", "Тумба"), ["Desk"] = ("Письменный стол", "Жазу үстелі"),
            ["Restored"] = ("Готово", "Дайын"), ["Back to Corridor"] = ("К комнатам", "Бөлмелерге"), ["Hint"] = ("Подсказка", "Кеңес"), ["Close"] = ("Закрыть", "Жабу"),
            ["Materials"] = ("Материалы", "Материалдар"), ["Moves left"] = ("Ходы", "Қалған жүріс"), ["Restart"] = ("Заново", "Қайта бастау"),
            ["Level Complete!"] = ("Готово!", "Дайын!"), ["Good as new!"] = ("Как новенькое!", "Жаңа сияқты!"),
            ["Time's up!"] = ("Время вышло!", "Уақыт бітті!"), ["No lives left"] = ("Жизни закончились", "Жан қалмады"), ["Out of moves!"] = ("Ходы закончились", "Жүріс қалмады!"),
            ["Try Again"] = ("Ещё раз", "Қайталау"), ["Back to Room"] = ("В комнату", "Бөлмеге қайту"),
            ["Tile the hob surround"] = ("Плитка у плиты", "Пеш жанындағы тақтайша"), ["Fit the fridge shelf"] = ("Полка холодильника", "Тоңазытқыш сөресі"),
            ["Lay the sink splashback"] = ("Фартук у мойки", "Раковина тұсындағы қабырға"), ["Inlay the tabletop"] = ("Мозаика на столе", "Үстелдегі өрнек"), ["Fitted"] = ("На месте", "Орнында"),
            ["Connect the taps"] = ("Соедини краны", "Крандарды қос"), ["Heart quilt"] = ("Сердце", "Жүрек"), ["Diamond embroidery"] = ("Ромб", "Ромб"), ["Little pine tapestry"] = ("Ёлочка", "Шырша"), ["Crown sampler"] = ("Корона", "Тәж"),
            ["Tool: cross"] = ("Крестик", "Айқыш"), ["Tool: stitch"] = ("Стежок", "Тігіс"),
            ["Drag the tiles into the tray. Fill every square. You can move a fitted piece again."] = ("Заполни поле фигурами без пробелов. Уже поставленные фигуры можно передвигать.", "Барлық торды пішіндермен толтыр. Орналасқан пішінді қайта жылжытуға болады."),
            ["Drag between matching valves. Cover every tile without crossing pipes. Drag back along a pipe to shorten it."] = ("Соедини одинаковые буквы. Займи все клетки, не пересекая трубы. Проведи назад, чтобы укоротить трубу.", "Бірдей әріптерді қос. Құбырларды қиылыстырмай барлық торды толтыр. Қысқарту үшін кері жүргіз."),
            ["Stitch the numbered groups. For 1 1, stitch two single squares with a gap. Tap a stitch again to undo it."] = ("Числа задают группы стежков. Для 1 1 оставь пропуск между двумя стежками.", "Сандар тігіс топтарын көрсетеді. 1 1 болса, екі тігістің арасын бос қалдыр."),
            ["Tap the gold stitch to remove it."] = ("Убери золотой стежок нажатием.", "Алтын түсті тігісті басып алып таста."), ["Tap the gold square to add a stitch."] = ("Добавь стежок в золотую клетку.", "Алтын түсті торға тігіс сал."),
            ["Swap neighboring pieces to line up three or more. Collect the materials shown before you run out of moves."] = ("Меняй соседние фигурки местами, собирая ряды от трёх. Собери материалы, пока есть ходы.", "Көршілес пішіндерді ауыстырып, кемінде үшеуін қатарға тіз. Жүріс біткенше материалдарды жина."),
            ["Room restored! Select an item to replay its puzzle."] = ("Всё готово! Выбери предмет для повторной игры.", "Бөлме дайын! Қайта ойнау үшін затты таңда."),
            ["Repair {0}"] = ("Почини предмет «{0}»", "Жөндейтін зат — {0}"), ["Replay {0}"] = ("Сыграть ещё раз — {0}", "Қайта ойнау — {0}"),
            ["Repair {0} first"] = ("Сначала отремонтируй «{0}»", "Алдымен «{0}» затын жөнде"),
            ["Lives"] = ("Жизни", "Жан"), ["Watch ad +1"] = ("Реклама +1 жизнь", "Жарнама +1 жан"), ["Ad unavailable"] = ("Реклама недоступна", "Жарнама қолжетімсіз")
        };

        private static Font fallback;
        public static event System.Action Changed;
        public static int Language { get; private set; } = PlayerPrefs.GetInt("language", 0);
        public static string Pick(string en, string ru, string kz) => Language == 1 ? ru : Language == 2 ? kz : en;
        public static string Get(string key) => Entries.TryGetValue(key, out var value) ? Pick(key, value.ru, value.kz) : key;

        public static void SetLanguage(int value)
        {
            Language = value;
            PlayerPrefs.SetInt("language", value);
            PlayerPrefs.Save();
            Refresh();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode) => Refresh();

        public static void Refresh()
        {
            foreach (var label in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                if (label.text.Length == 0) continue;
                foreach (var entry in Entries)
                {
                    if (label.text != entry.Key && label.text != entry.Value.ru && label.text != entry.Value.kz) continue;
                    Apply(label, entry.Key);
                    break;
                }
            }
        }

        public static void Apply(Text label, string source)
        {
            if (Language != 0)
            {
                if (fallback == null) fallback = Font.CreateDynamicFontFromOSFont(new[] { "Roboto", "Arial", "Segoe UI", "Helvetica Neue", "Noto Sans" }, 40);
                label.font = fallback != null ? fallback : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (!label.resizeTextForBestFit)
            {
                label.resizeTextMaxSize = label.fontSize;
                label.resizeTextMinSize = Mathf.Min(18, label.fontSize);
                label.resizeTextForBestFit = true;
            }
            label.text = Get(source);
        }
    }
}
