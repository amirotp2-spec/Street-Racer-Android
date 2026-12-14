using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StreetRacer
{
    /// <summary>Language selection facade backed by the persistent player profile.</summary>
    public static class Locale
    {
        public static string Language
        {
            get { return PlayerProfile.Language; }
            set { PlayerProfile.SetLanguage(value); }
        }

        public static bool IsPersian
        {
            get { return string.Equals(Language, "fa", StringComparison.OrdinalIgnoreCase); }
        }

        public static string T(string key)
        {
            return Localization.T(key);
        }

        public static void ConfigureText(Text text)
        {
            Localization.ConfigureText(text);
        }
    }

    /// <summary>Built-in English and Persian labels plus basic Arabic joining for legacy Unity UI Text.</summary>
    public static class Localization
    {
        private struct ArabicForm
        {
            public char isolated;
            public char final;
            public char initial;
            public char medial;
            public bool joinsPrevious;
            public bool joinsNext;

            public ArabicForm(char isolated, char final, char initial, char medial, bool joinsPrevious, bool joinsNext)
            {
                this.isolated = isolated;
                this.final = final;
                this.initial = initial;
                this.medial = medial;
                this.joinsPrevious = joinsPrevious;
                this.joinsNext = joinsNext;
            }
        }

        private static readonly Dictionary<string, string> English = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "play", "Play" }, { "race", "Race" }, { "garage", "Garage" },
            { "vehicles", "Vehicles" }, { "vehicle", "Vehicle" }, { "select_vehicle", "Select Vehicle" },
            { "unlock", "Unlock" }, { "locked", "Locked" }, { "upgrade", "Upgrade" },
            { "upgrades", "Upgrades" }, { "engine", "Engine" }, { "turbo", "Turbo" },
            { "brakes", "Brakes" }, { "tires", "Tires" }, { "handling", "Handling" },
            { "nitro", "Nitro" }, { "level", "Level" }, { "currency", "Currency" },
            { "coins", "Coins" }, { "settings", "Settings" }, { "audio", "Audio" },
            { "controls", "Controls" }, { "sensitivity", "Sensitivity" }, { "tilt_controls", "Tilt Controls" },
            { "language", "Language" }, { "english", "English" }, { "persian", "Persian" },
            { "master_volume", "Master Volume" }, { "music_volume", "Music Volume" },
            { "sfx_volume", "Sound Effects" }, { "best_time", "Best Time" },
            { "new_record", "New Record!" }, { "race_complete", "Race Complete" },
            { "races_completed", "Races Completed" }, { "pause", "Pause" },
            { "resume", "Resume" }, { "restart", "Restart" }, { "main_menu", "Main Menu" },
            { "back", "Back" }, { "confirm", "Confirm" }, { "cancel", "Cancel" },
            { "loading", "Loading..." }, { "career", "Career" }, { "quick_race", "Quick Race" },
            { "time_trial", "Time Trial" }, { "drift", "Drift" }, { "sprint", "Sprint" },
            { "circuit", "Circuit" }, { "elimination", "Elimination" }, { "lap", "Lap" },
            { "position", "Position" }, { "finish", "Finish" }, { "speed", "Speed" },
            { "buy", "Buy" }, { "max_level", "Max Level" }, { "not_enough_currency", "Not enough coins" }
        };

        private static readonly Dictionary<string, string> Persian = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "play", "بازی" }, { "race", "مسابقه" }, { "garage", "گاراژ" },
            { "vehicles", "خودروها" }, { "vehicle", "خودرو" }, { "select_vehicle", "انتخاب خودرو" },
            { "unlock", "باز کردن" }, { "locked", "قفل" }, { "upgrade", "ارتقا" },
            { "upgrades", "ارتقاها" }, { "engine", "موتور" }, { "turbo", "توربو" },
            { "brakes", "ترمز" }, { "tires", "لاستیک‌ها" }, { "handling", "فرمان‌پذیری" },
            { "nitro", "نیترو" }, { "level", "سطح" }, { "currency", "اعتبار" },
            { "coins", "سکه" }, { "settings", "تنظیمات" }, { "audio", "صدا" },
            { "controls", "کنترل‌ها" }, { "sensitivity", "حساسیت" }, { "tilt_controls", "کنترل با حرکت" },
            { "language", "زبان" }, { "english", "انگلیسی" }, { "persian", "فارسی" },
            { "master_volume", "صدای اصلی" }, { "music_volume", "صدای موسیقی" },
            { "sfx_volume", "جلوه‌های صوتی" }, { "best_time", "بهترین زمان" },
            { "new_record", "رکورد جدید!" }, { "race_complete", "پایان مسابقه" },
            { "races_completed", "مسابقه‌های کامل‌شده" }, { "pause", "توقف" },
            { "resume", "ادامه" }, { "restart", "شروع دوباره" }, { "main_menu", "منوی اصلی" },
            { "back", "بازگشت" }, { "confirm", "تأیید" }, { "cancel", "لغو" },
            { "loading", "در حال بارگذاری..." }, { "career", "مسابقات حرفه‌ای" },
            { "quick_race", "مسابقه سریع" }, { "time_trial", "ثبت زمان" },
            { "drift", "دریفت" }, { "sprint", "اسپرینت" }, { "circuit", "پیست" },
            { "elimination", "حذفی" }, { "lap", "دور" }, { "position", "جایگاه" },
            { "finish", "پایان" }, { "speed", "سرعت" }, { "buy", "خرید" },
            { "max_level", "حداکثر سطح" }, { "not_enough_currency", "سکه کافی نیست" }
        };

        private static readonly Dictionary<string, string> UiPersian = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "NIGHT RUNS  /  OWN THE CITY", "رانندگی شبانه  /  شهر را فتح کن" },
            { "GARAGE / EVENT SELECT", "گاراژ  /  انتخاب رویداد" },
            { "YOUR NEXT RUN STARTS HERE", "مسابقه بعدی از اینجا شروع می‌شود" },
            { "SETTINGS", "تنظیمات" }, { "START RACE", "شروع مسابقه" },
            { "SELECT VEHICLE", "انتخاب خودرو" }, { "INSTALL UPGRADE", "نصب ارتقا" },
            { "MAX LEVEL", "حداکثر سطح" }, { "UPGRADE", "ارتقا" },
            { "RACE PAUSED", "مسابقه متوقف شد" }, { "RESUME", "ادامه" },
            { "RESTART RACE", "شروع دوباره مسابقه" }, { "MAIN MENU", "منوی اصلی" },
            { "RACE COMPLETE", "پایان مسابقه" }, { "VICTORY", "پیروزی" },
            { "GARAGE", "گاراژ" }, { "RACE AGAIN", "مسابقه دوباره" },
            { "CREDITS  5,000", "اعتبار  ۵٬۰۰۰" }, { "CREDITS", "اعتبار" },
            { "TOP SPEED", "حداکثر سرعت" }, { "STEERING", "فرمان" },
            { "KM/H", "کیلومتر بر ساعت" }, { "LAP", "دور" }, { "POS", "رتبه" },
            { "STEER LEFT", "فرمان چپ" }, { "STEER RIGHT", "فرمان راست" },
            { "BRAKE", "ترمز" }, { "GAS", "گاز" }, { "DRIFT", "دریفت" }, { "N₂O", "نیترو" },
            { "LANGUAGE: ENGLISH", "زبان: انگلیسی" }, { "ENGLISH", "انگلیسی" },
            { "SENSITIVITY", "حساسیت" }, { "MASTER VOLUME", "صدای اصلی" },
            { "LIGHTING: NIGHT", "نورپردازی: شب" }, { "LIGHTING: DAY", "نورپردازی: روز" },
            { "RAIN: ON", "باران: روشن" }, { "RAIN: OFF", "باران: خاموش" },
            { "BACK", "بازگشت" }
        };

        private static readonly Dictionary<char, ArabicForm> Forms = BuildForms();

        private static Dictionary<char, ArabicForm> BuildForms()
        {
            var forms = new Dictionary<char, ArabicForm>();
            Add(forms, '\u0621', '\uFE80', '\0', '\0', '\0', false, false);
            Add(forms, '\u0622', '\uFE81', '\uFE82', '\0', '\0', true, false);
            Add(forms, '\u0623', '\uFE83', '\uFE84', '\0', '\0', true, false);
            Add(forms, '\u0624', '\uFE85', '\uFE86', '\0', '\0', true, false);
            Add(forms, '\u0625', '\uFE87', '\uFE88', '\0', '\0', true, false);
            Add(forms, '\u0626', '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C', true, true);
            Add(forms, '\u0627', '\uFE8D', '\uFE8E', '\0', '\0', true, false);
            Add(forms, '\u0628', '\uFE8F', '\uFE90', '\uFE91', '\uFE92', true, true);
            Add(forms, '\u067E', '\uFB56', '\uFB57', '\uFB58', '\uFB59', true, true);
            Add(forms, '\u0629', '\uFE93', '\uFE94', '\0', '\0', true, false);
            Add(forms, '\u062A', '\uFE95', '\uFE96', '\uFE97', '\uFE98', true, true);
            Add(forms, '\u062B', '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C', true, true);
            Add(forms, '\u062C', '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0', true, true);
            Add(forms, '\u0686', '\uFB7A', '\uFB7B', '\uFB7C', '\uFB7D', true, true);
            Add(forms, '\u062D', '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4', true, true);
            Add(forms, '\u062E', '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8', true, true);
            Add(forms, '\u062F', '\uFEA9', '\uFEAA', '\0', '\0', true, false);
            Add(forms, '\u0630', '\uFEAB', '\uFEAC', '\0', '\0', true, false);
            Add(forms, '\u0631', '\uFEAD', '\uFEAE', '\0', '\0', true, false);
            Add(forms, '\u0632', '\uFEAF', '\uFEB0', '\0', '\0', true, false);
            Add(forms, '\u0698', '\uFB8A', '\uFB8B', '\0', '\0', true, false);
            Add(forms, '\u0633', '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4', true, true);
            Add(forms, '\u0634', '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8', true, true);
            Add(forms, '\u0635', '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC', true, true);
            Add(forms, '\u0636', '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0', true, true);
            Add(forms, '\u0637', '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4', true, true);
            Add(forms, '\u0638', '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8', true, true);
            Add(forms, '\u0639', '\uFEC9', '\uFECA', '\uFECB', '\uFECC', true, true);
            Add(forms, '\u063A', '\uFECD', '\uFECE', '\uFECF', '\uFED0', true, true);
            Add(forms, '\u0641', '\uFED1', '\uFED2', '\uFED3', '\uFED4', true, true);
            Add(forms, '\u0642', '\uFED5', '\uFED6', '\uFED7', '\uFED8', true, true);
            Add(forms, '\u0643', '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC', true, true);
            Add(forms, '\u06A9', '\uFB8E', '\uFB8F', '\uFB90', '\uFB91', true, true);
            Add(forms, '\u06AF', '\uFB92', '\uFB93', '\uFB94', '\uFB95', true, true);
            Add(forms, '\u0644', '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0', true, true);
            Add(forms, '\u0645', '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4', true, true);
            Add(forms, '\u0646', '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8', true, true);
            Add(forms, '\u0647', '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC', true, true);
            Add(forms, '\u0648', '\uFEED', '\uFEEE', '\0', '\0', true, false);
            Add(forms, '\u0649', '\uFEEF', '\uFEF0', '\0', '\0', true, false);
            Add(forms, '\u064A', '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4', true, true);
            Add(forms, '\u06CC', '\uFBFC', '\uFBFD', '\uFBFE', '\uFBFF', true, true);
            return forms;
        }

        private static void Add(Dictionary<char, ArabicForm> target, char source, char isolated, char final,
            char initial, char medial, bool joinsPrevious, bool joinsNext)
        {
            target[source] = new ArabicForm(isolated, final, initial, medial, joinsPrevious, joinsNext);
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return key ?? string.Empty;
            string value;
            if (Locale.IsPersian && Persian.TryGetValue(key, out value)) return value;
            if (English.TryGetValue(key, out value)) return value;
            return key;
        }

        /// <summary>Translate known UI captions and shape Persian text for Unity's left-to-right TextGenerator.</summary>
        public static string Present(string text)
        {
            if (string.IsNullOrEmpty(text) || !Locale.IsPersian) return text ?? string.Empty;
            string translated;
            if (UiPersian.TryGetValue(text, out translated)) text = translated;
            return ShapePersian(text);
        }

        /// <summary>Basic Persian Arabic joining and visual word order for simple UI labels and counters.</summary>
        public static string ShapePersian(string text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
            string[] words = text.Split(' ');
            StringBuilder output = new StringBuilder(text.Length + 8);
            for (int wordIndex = words.Length - 1; wordIndex >= 0; wordIndex--)
            {
                if (wordIndex != words.Length - 1) output.Append(' ');
                string word = words[wordIndex];
                bool hasArabic = false;
                for (int i = 0; i < word.Length; i++)
                    if (Forms.ContainsKey(word[i])) { hasArabic = true; break; }
                if (hasArabic) output.Append(ShapeArabicWord(word));
                else output.Append(word);
            }
            return output.ToString();
        }

        private static string ShapeArabicWord(string word)
        {
            char[] shaped = word.ToCharArray();
            for (int i = 0; i < word.Length; i++)
            {
                ArabicForm current;
                if (!Forms.TryGetValue(word[i], out current)) continue;
                bool joinsPrevious = false;
                bool joinsNext = false;
                if (i > 0)
                {
                    ArabicForm previous;
                    joinsPrevious = Forms.TryGetValue(word[i - 1], out previous) && current.joinsPrevious && previous.joinsNext;
                }
                if (i + 1 < word.Length)
                {
                    ArabicForm next;
                    joinsNext = Forms.TryGetValue(word[i + 1], out next) && current.joinsNext && next.joinsPrevious;
                }
                if (joinsPrevious && joinsNext && current.medial != '\0') shaped[i] = current.medial;
                else if (joinsPrevious && current.final != '\0') shaped[i] = current.final;
                else if (joinsNext && current.initial != '\0') shaped[i] = current.initial;
                else if (current.isolated != '\0') shaped[i] = current.isolated;
            }
            Array.Reverse(shaped);
            return new string(shaped);
        }

        public static void ConfigureText(Text text)
        {
            if (text == null) return;
            if (!Locale.IsPersian) return;
            if (text.alignment == TextAnchor.MiddleLeft) text.alignment = TextAnchor.MiddleRight;
            else if (text.alignment == TextAnchor.UpperLeft) text.alignment = TextAnchor.UpperRight;
            else if (text.alignment == TextAnchor.LowerLeft) text.alignment = TextAnchor.LowerRight;
        }
    }
}
