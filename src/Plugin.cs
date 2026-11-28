using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using TMPro;

namespace LittleWitchBrasil.Runtime
{
    [BepInPlugin("br.littlewitch.translation", "Little Witch Brasil PT-BR", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal static Locale Portuguese;
        private TranslationData data;
        private RuntimeTables tables;
        private readonly RuntimeFonts fonts = new RuntimeFonts();
        private readonly HashSet<int> databases = new HashSet<int>();
        private readonly HashSet<int> questTables = new HashSet<int>();
        private Harmony harmony;
        private bool registering;
        private void OnDestroy() { Logger.LogWarning("LWB plugin component destroyed"); }
        private void Awake()
        {
            // The game's startup cleanup removes ordinary persistent objects.
            gameObject.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(gameObject);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--lwb-test-background") >= 0) Application.runInBackground = true;
            string legacy = Path.Combine(Paths.GameRootPath, "LWIW_Data/StreamingAssets/aa/StandaloneWindows64/littlewitchbrasil-string-tables-pt-br.bundle");
            if (File.Exists(legacy))
            {
                Logger.LogError("Tradução manual detectada. Restaure os originais antes de usar o plugin de tradução. Nenhum arquivo foi alterado.");
                enabled = false; return;
            }
            try
            {
                data = new TranslationData();
                Instance = this;
                harmony = new Harmony("br.littlewitch.translation");
                Patch(typeof(LocalizationSettings), "GetAvailableLocales", "AvailableLocalesPostfix", false);
                Patch(AccessTools.TypeByName("SunnySideUp.LocalizationSetter"), "Awake", "MenuPrefix", true);
                Patch(AccessTools.TypeByName("SunnySideUp.LocalizationSetter"), "OnEnable", "MenuEnablePrefix", true);
                Patch(AccessTools.TypeByName("SunnySideUp.DialogueSystemLocaleInitializer"), "LoadAndRegisterLocalizedDatabase", "DialogueLocalePrefix", true);
                Patch(typeof(DialogueManager), "AddDatabase", "DatabasePrefix", true);
                Patch(typeof(TMP_FontAsset), "ReadFontAssetDefinition", "FontPostfix", false);
                Patch(AccessTools.TypeByName("GameplayIngredients.Events.OnMessageEvent"), "OnEnable", "IntroAttach", false);
                Patch(AccessTools.TypeByName("GameplayIngredients.Events.OnMessageEvent"), "Execute", "IntroExecute", true);
                harmony.Patch(AccessTools.Method(AccessTools.TypeByName("SunnySideUp.TimeHUDController"), "RefreshView"), transpiler: new HarmonyMethod(typeof(Plugin), "CalendarTranspiler"));
                harmony.Patch(AccessTools.Method(typeof(PixelCrushers.TextTable), "GetLanguageID", new[] { typeof(string) }), new HarmonyMethod(typeof(Plugin), "QuestPrefix"));
                harmony.Patch(AccessTools.Method(typeof(PixelCrushers.TextTable), "GetFieldTextForLanguage", new[] { typeof(int), typeof(int) }), new HarmonyMethod(typeof(Plugin), "QuestPrefix"));
                tables = new RuntimeTables(data);
                RegisterLocale(LocalizationSettings.AvailableLocales);
                LocalizationSettings.StartupLocaleSelectors.Insert(0, new SavedPortugueseSelector());
                Logger.LogInfo("Plugin PT-BR carregado: 25 tabelas e 48.702 campos de diálogo. Arquivos originais preservados.");
                var runner = new GameObject("LittleWitchBrasil.Runtime");
                runner.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(runner);
                runner.AddComponent<RuntimeDriver>();
                StartCoroutine(Initialize());
            }
            catch (Exception e)
            {
                if (harmony != null) harmony.UnpatchSelf();
                Instance = null; Logger.LogError(e); enabled = false;
            }
        }
        internal void RefreshSelectors()
        {
            Type type = AccessTools.TypeByName("SunnySideUp.LocalizationSetter");
            foreach (var selector in Resources.FindObjectsOfTypeAll(type))
            {
                var component = selector as Component;
                if (component == null || !component.gameObject.scene.IsValid()) continue;
                var dictionary = AccessTools.Field(type, "_localeIndexDictionary").GetValue(selector) as Dictionary<string, int>;
                if (dictionary != null && dictionary.ContainsKey("pt-BR")) continue;
                MenuEnablePrefix(selector);
                if (component.gameObject.activeInHierarchy) AccessTools.Method(type, "OnEnable").Invoke(selector, null);
            }
        }
        internal IEnumerator RunChecks() { return SelfTest(); }
        private void Patch(Type type, string name, string callback, bool prefix)
        {
            if (type == null) throw new MissingMemberException(name + " type not found");
            MethodInfo method = AccessTools.Method(type, name);
            if (method == null) throw new MissingMethodException(type.FullName, name);
            var patch = new HarmonyMethod(typeof(Plugin), callback);
            harmony.Patch(method, prefix ? patch : null, prefix ? null : patch);
        }
        private IEnumerator Initialize()
        {
            Logger.LogInfo("Aguardando inicialização das tabelas de localização...");
            var initialization = LocalizationSettings.InitializationOperation;
            while (!initialization.IsDone) yield return null;
            RegisterLocale(LocalizationSettings.AvailableLocales);
            try { fonts.Load(Paths.GameRootPath); Logger.LogInfo("Fontes runtime prontas: " + fonts.Count + ". Nenhum bundle do jogo foi escrito."); }
            catch (Exception e) { Logger.LogError("Não foi possível carregar os acentos: " + e); }
            Logger.LogInfo("Locale ativo: " + LocalizationSettings.SelectedLocale.Identifier.Code);
            foreach (var locale in LocalizationSettings.AvailableLocales.Locales) Logger.LogInfo("Idioma disponível: " + locale.Identifier.Code + " / " + locale.LocaleName);
            Type selectorType = AccessTools.TypeByName("SunnySideUp.LocalizationSetter");
            foreach (var selector in Resources.FindObjectsOfTypeAll(selectorType)) LogSelector(selector);
        }
        private void RegisterLocale(ILocalesProvider provider)
        {
            if (provider == null || registering) return;
            registering = true;
            try
            {
                foreach (var locale in provider.Locales)
                    if (locale.Identifier.Code == "pt-BR") { Portuguese = locale; return; }
                Portuguese = Locale.CreateLocale("pt-BR");
                Portuguese.LocaleName = "Português (Brasil)";
                Portuguese.name = "LittleWitchBrasil.PortugueseBrazil";
                Portuguese.hideFlags = HideFlags.DontUnloadUnusedAsset;
                provider.AddLocale(Portuguese);
            }
            finally { registering = false; }
        }
        private static void AvailableLocalesPostfix(ILocalesProvider __result)
        {
            if (Instance != null) Instance.RegisterLocale(__result);
        }
        private static void MenuPrefix(object __instance)
        {
            if (Instance == null || Portuguese == null) return;
            try
            {
                var field = AccessTools.Field(__instance.GetType(), "_localeNames");
                var names = (Array)field.GetValue(__instance);
                Type row = field.FieldType.GetElementType();
                FieldInfo locale = row.GetField("Locale"), name = row.GetField("Name");
                foreach (var existing in names)
                    if (((Locale)locale.GetValue(existing)).Identifier.Code == "pt-BR") return;
                var expanded = Array.CreateInstance(row, names.Length + 1);
                Array.Copy(names, expanded, names.Length);
                object added = Activator.CreateInstance(row);
                locale.SetValue(added, Portuguese);
                name.SetValue(added, new LocalizedString("UI", RuntimeTables.LanguageNameId));
                expanded.SetValue(added, names.Length);
                field.SetValue(__instance, expanded);
                Instance.Logger.LogInfo("Português (Brasil) adicionado ao seletor de idioma.");
            }
            catch (Exception e) { Instance.Logger.LogError("Seletor de idioma: " + e); }
        }
        private static void MenuEnablePrefix(object __instance)
        {
            if (Instance == null) return;
            MenuPrefix(__instance);
            var dictionary = AccessTools.Field(__instance.GetType(), "_localeIndexDictionary").GetValue(__instance) as Dictionary<string, int>;
            if (dictionary == null || !dictionary.ContainsKey("pt-BR")) AccessTools.Method(__instance.GetType(), "Awake").Invoke(__instance, null);
            LogSelector(__instance);
        }
        private static void LogSelector(object selector)
        {
            if (Instance == null) return;
            var names = (Array)AccessTools.Field(selector.GetType(), "_localeNames").GetValue(selector);
            var lines = new List<string>();
            foreach (var entry in names)
            {
                var locale = entry.GetType().GetField("Locale").GetValue(entry) as Locale;
                var label = entry.GetType().GetField("Name").GetValue(entry) as LocalizedString;
                lines.Add((locale == null ? "null" : locale.Identifier.Code) + "=" + (label == null ? "null" : label.TableEntryReference.ToString()));
            }
            Instance.Logger.LogInfo("Seletor nativo: " + string.Join("; ", lines.ToArray()));
        }
        private IEnumerator SelfTest()
        {
            Logger.LogInfo("SELFTEST started");
            Locale english = LocalizationSettings.AvailableLocales.GetLocale("en");
            int checkedEntries = 0;
            foreach (var pair in data.Tables)
            {
                var en = LocalizationSettings.StringDatabase.GetTableAsync(pair.Key, english);
                while (!en.IsDone) yield return null;
                var before = new Dictionary<long, string>();
                if (en.Result == null) { Logger.LogError("SELFTEST missing English table " + pair.Key); yield break; }
                foreach (var entry in en.Result.Values) before[entry.KeyId] = entry.Value;
                var pt = LocalizationSettings.StringDatabase.GetTableAsync(pair.Key, Portuguese);
                while (!pt.IsDone) yield return null;
                if (pt.Result == null || pt.Result == en.Result) { Logger.LogError("SELFTEST invalid PT table " + pair.Key); yield break; }
                foreach (var entry in pair.Value)
                {
                    var value = pt.Result.GetEntry(entry.Key);
                    if (value == null || value.Value != entry.Value) { Logger.LogError("SELFTEST wrong PT text " + pair.Key + ":" + entry.Key); yield break; }
                    checkedEntries++;
                }
                foreach (var entry in before)
                    if (en.Result.GetEntry(entry.Key).Value != entry.Value) { Logger.LogError("SELFTEST English was mutated " + pair.Key + ":" + entry.Key); yield break; }
            }
            Logger.LogInfo("SELFTEST PASS: " + checkedEntries + " textos PT-BR em 25 tabelas; inglês preservado.");
            var database = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<DialogueDatabase>("DialogueDB_en.asset");
            while (!database.IsDone) yield return null;
            if (database.Result == null) { Logger.LogError("SELFTEST missing dialogue DB"); yield break; }
            DatabasePrefix(database.Result);
            int count = 0;
            foreach (var conversation in database.Result.conversations)
                foreach (var entry in conversation.dialogueEntries)
                {
                    string expected;
                    if (!data.Dialogue.TryGetValue(TranslationData.DialogueKey(conversation.id, entry.id), out expected)) continue;
                    if (Field.LookupValue(entry.fields, "pt-BR") != expected) { Logger.LogError("SELFTEST incorrect dialogue"); yield break; }
                    count++;
                }
            Logger.LogInfo("SELFTEST PASS: " + count + " campos de diálogo PT-BR.");
            UnityEngine.AddressableAssets.Addressables.Release(database);
            int quests = 0;
            foreach (var table in Resources.FindObjectsOfTypeAll<PixelCrushers.TextTable>())
            {
                Dictionary<int, string> entries;
                if (!data.Quests.TryGetValue(table.name, out entries)) continue;
                QuestPrefix(table);
                foreach (var entry in entries)
                    if (table.GetFieldTextForLanguage(entry.Key, "pt-BR") != entry.Value) { Logger.LogError("SELFTEST incorrect quest " + table.name); yield break; }
                quests++;
            }
            Logger.LogInfo("SELFTEST: " + quests + " tabelas de missões carregadas verificadas; total esperado durante o jogo: 19.");
        }
        private static void DialogueLocalePrefix(ref string __0)
        {
            if (__0 == "pt-BR") __0 = "en";
        }
        private static void DatabasePrefix(DialogueDatabase __0)
        {
            if (Instance == null || __0 == null || !Instance.databases.Add(__0.GetInstanceID())) return;
            int changed = 0;
            foreach (var conversation in __0.conversations)
                foreach (var entry in conversation.dialogueEntries)
                {
                    string text;
                    if (!Instance.data.Dialogue.TryGetValue(TranslationData.DialogueKey(conversation.id, entry.id), out text)) continue;
                    Field.SetValue(entry.fields, "pt-BR", text);
                    changed++;
                }
            Instance.Logger.LogInfo("Campos PT-BR adicionados em memória aos diálogos: " + changed);
        }
        private static void FontPostfix(TMP_FontAsset __instance)
        {
            if (Instance != null) Instance.fonts.Attach(__instance);
        }
        private static void IntroAttach(MonoBehaviour __instance)
        {
            if (Instance == null) return;
            string message = (string)AccessTools.Field(__instance.GetType(), "MessageName").GetValue(__instance);
            MethodInfo execute = AccessTools.Method(__instance.GetType(), "Execute");
            CommunityIntro.Attach(__instance, message, sender => execute.Invoke(__instance, new object[] { sender }));
        }
        private static bool IntroExecute(MonoBehaviour __instance, GameObject __0)
        {
            if (Instance == null) return true;
            string message = (string)AccessTools.Field(__instance.GetType(), "MessageName").GetValue(__instance);
            return !CommunityIntro.Intercept(__instance, message, __0);
        }
        private static IEnumerable<CodeInstruction> CalendarTranspiler(IEnumerable<CodeInstruction> source)
        {
            var instructions = new List<CodeInstruction>(source);
            CodeInstruction day = null;
            for (int i = 0; i < instructions.Count - 1; i++)
            {
                var method = instructions[i].operand as MethodInfo;
                if (method != null && method.Name == "GetDayOfWeek")
                {
                    var store = instructions[i + 1];
                    if (store.opcode == OpCodes.Stloc_0) day = new CodeInstruction(OpCodes.Ldloc_0);
                    else if (store.opcode == OpCodes.Stloc_1) day = new CodeInstruction(OpCodes.Ldloc_1);
                    else if (store.opcode == OpCodes.Stloc_2) day = new CodeInstruction(OpCodes.Ldloc_2);
                    else if (store.opcode == OpCodes.Stloc_3) day = new CodeInstruction(OpCodes.Ldloc_3);
                    else if (store.opcode == OpCodes.Stloc_S) day = new CodeInstruction(OpCodes.Ldloc_S, store.operand);
                    else if (store.opcode == OpCodes.Stloc) day = new CodeInstruction(OpCodes.Ldloc, store.operand);
                }
            }
            if (day == null) throw new InvalidOperationException("Calendar day local was not found");
            int inserted = 0;
            foreach (var instruction in instructions)
            {
                yield return instruction;
                var method = instruction.operand as MethodInfo;
                if (method != null && method.DeclaringType == typeof(string) && method.Name == "ToUpper" && method.GetParameters().Length == 0)
                {
                    yield return day;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Plugin), "Weekday"));
                    inserted++;
                }
            }
            if (inserted != 1) throw new InvalidOperationException("Unexpected calendar method structure");
        }
        private static string Weekday(string original, DayOfWeek day)
        {
            Locale selected = LocalizationSettings.SelectedLocale;
            return selected != null && selected.Identifier.Code == "pt-BR" && (int)day >= 0 && (int)day <= 6
                ? "DOMSEGTERQUAQUISEXSAB".Substring((int)day * 3, 3) : original;
        }
        private static void QuestPrefix(PixelCrushers.TextTable __instance)
        {
            if (Instance == null || __instance == null || !Instance.questTables.Add(__instance.GetInstanceID())) return;
            Dictionary<int, string> entries;
            if (!Instance.data.Quests.TryGetValue(__instance.name, out entries)) return;
            __instance.AddLanguage("pt-BR");
            int language = __instance.languages["pt-BR"];
            foreach (var entry in entries)
                if (__instance.HasField(entry.Key)) __instance.SetFieldTextForLanguage(entry.Key, language, entry.Value);
            Instance.Logger.LogInfo("Tabela de missões PT-BR em memória: " + __instance.name);
        }
        private sealed class SavedPortugueseSelector : IStartupLocaleSelector
        {
            public Locale GetStartupLocale(ILocalesProvider availableLocales)
            {
                return PlayerPrefs.GetString("SelectedLanguageCode", "") == "pt-BR" ? availableLocales.GetLocale("pt-BR") : null;
            }
        }
    }
}
