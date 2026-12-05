using System.IO;
using NUnit.Framework;
using ResourceMetadataTool.Editor;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace ResourceMetadataTool.Tests
{
    public class ResourceEditorLocalizationTests
    {
        [TestCase("ko", "로컬 파일 추가", "현재 그룹 유지 (UI/{0})")]
        [TestCase("ja", "ローカルファイルを追加", "現在のグループを維持 (UI/{0})")]
        [TestCase("zh_hans", "添加本地文件", "保留当前组（UI/{0}）")]
        [TestCase("zh_hant", "新增本機檔案", "保留目前群組（UI/{0}）")]
        public void UnityImportsTranslationsAndPreservesUserSuppliedGroupNames(string locale, string caption, string group)
        {
            string assembly = typeof(ResourceMetadataWindow).Assembly.GetName().Name;
            string definition = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly);
            string folder = Path.GetDirectoryName(definition).Replace('\\', '/');
            var translations = AssetDatabase.LoadAssetAtPath<LocalizationAsset>($"{folder}/Localization/{locale}.po");
            Assert.IsNotNull(translations);
            Assert.AreEqual(caption, translations.GetLocalizedString("Add Local File"));
            Assert.AreEqual(group, string.Format(translations.GetLocalizedString("Keep current group ({0})"), "UI/{0}"));
        }

        [Test]
        public void EditorCatalogValidationUsesTheActiveLanguageAndIdentifiesTheRow()
        {
            var badJson = Assert.Throws<InvalidDataException>(parseBrokenJson);
            Assert.AreEqual(ResourceEditorText.Get("The file does not contain valid JSON."), badJson.Message);
            var badGuid = Assert.Throws<InvalidDataException>(parseInvalidGuid);
            Assert.AreEqual(ResourceEditorText.Format("Entry {0} has an invalid asset GUID.", 1), badGuid.Message);
        }

        private static void parseBrokenJson()
        {
            ResourceCatalogFile.Parse("{ broken }");
        }

        private static void parseInvalidGuid()
        {
            ResourceCatalogFile.Parse("{\"version\":0,\"resources\":[{\"resource\":{\"guid\":\"invalid\"}}]}");
        }
    }
}
