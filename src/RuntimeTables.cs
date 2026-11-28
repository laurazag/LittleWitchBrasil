using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace LittleWitchBrasil.Runtime
{
    internal sealed class RuntimeTables : ITableProvider, ITablePostprocessor
    {
        public const long LanguageNameId = 783251984102938645L;
        public readonly TranslationData Data;
        private readonly ITableProvider previousStrings, previousAssets;
        private readonly ITablePostprocessor previousPostprocessor;
        public RuntimeTables(TranslationData data)
        {
            Data = data;
            previousStrings = LocalizationSettings.StringDatabase.TableProvider;
            previousAssets = LocalizationSettings.AssetDatabase.TableProvider;
            previousPostprocessor = LocalizationSettings.StringDatabase.TablePostprocessor;
            LocalizationSettings.StringDatabase.TableProvider = this;
            LocalizationSettings.AssetDatabase.TableProvider = this;
            LocalizationSettings.StringDatabase.TablePostprocessor = this;
        }
        public AsyncOperationHandle<TTable> ProvideTableAsync<TTable>(string name, Locale locale) where TTable : LocalizationTable
        {
            if (locale == null || locale.Identifier.Code != "pt-BR")
            {
                ITableProvider previous = typeof(TTable) == typeof(StringTable) ? previousStrings : previousAssets;
                return previous == null ? default(AsyncOperationHandle<TTable>) : previous.ProvideTableAsync<TTable>(name, locale);
            }
            Locale english = LocalizationSettings.AvailableLocales.GetLocale("en");
            if (english == null) return default(AsyncOperationHandle<TTable>);
            if (typeof(TTable) == typeof(StringTable))
            {
                var operation = LocalizationSettings.StringDatabase.GetTableAsync(name, english);
                return Addressables.ResourceManager.CreateChainOperation<TTable, StringTable>(operation, loaded =>
                {
                    if (loaded.Status != AsyncOperationStatus.Succeeded || loaded.Result == null)
                        return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, "English table unavailable: " + name);
                    StringTable translated = ScriptableObject.CreateInstance<StringTable>();
                    translated.SharedData = loaded.Result.SharedData;
                    foreach (var original in loaded.Result.Values)
                    {
                        var entry = translated.AddEntry(original.KeyId, original.Value);
                        entry.IsSmart = original.IsSmart;
                    }
                    translated.name = "LittleWitchBrasil." + loaded.Result.TableCollectionName;
                    translated.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    translated.LocaleIdentifier = new LocaleIdentifier("pt-BR");
                    Dictionary<long, string> entries;
                    if (Data.Tables.TryGetValue(loaded.Result.TableCollectionName, out entries))
                        foreach (var entry in entries) translated.AddEntry(entry.Key, entry.Value);
                    PostprocessTable(translated);
                    return Addressables.ResourceManager.CreateCompletedOperation((TTable)(LocalizationTable)translated, null);
                });
            }
            if (typeof(TTable) == typeof(AssetTable))
            {
                var operation = LocalizationSettings.AssetDatabase.GetTableAsync(name, english);
                return Addressables.ResourceManager.CreateChainOperation<TTable, AssetTable>(operation, loaded =>
                {
                    if (loaded.Status != AsyncOperationStatus.Succeeded || loaded.Result == null)
                        return Addressables.ResourceManager.CreateCompletedOperation<TTable>(null, "English asset table unavailable: " + name);
                    AssetTable translated = UnityEngine.Object.Instantiate(loaded.Result);
                    translated.name = "LittleWitchBrasil." + loaded.Result.TableCollectionName;
                    translated.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    translated.LocaleIdentifier = new LocaleIdentifier("pt-BR");
                    return Addressables.ResourceManager.CreateCompletedOperation((TTable)(LocalizationTable)translated, null);
                });
            }
            return default(AsyncOperationHandle<TTable>);
        }
        public void PostprocessTable(LocalizationTable table)
        {
            if (previousPostprocessor != null) previousPostprocessor.PostprocessTable(table);
            StringTable strings = table as StringTable;
            if (strings == null || strings.TableCollectionName != "UI") return;
            if (!strings.SharedData.Contains(LanguageNameId)) strings.SharedData.AddKey("LittleWitchBrasil_LanguageName", LanguageNameId);
            strings.AddEntry(LanguageNameId, "Português (Brasil)");
        }
    }
}
