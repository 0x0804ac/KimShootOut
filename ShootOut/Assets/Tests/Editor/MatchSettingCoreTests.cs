using NUnit.Framework;

namespace ShootOut.MatchSetting.Tests
{
    public sealed class MatchSettingCoreTests
    {
        private const int MATCHES_TO_WIN_ID = 0;
        private const int SELECTION_TIME_LIMIT_ID = 2;

        [TestCase(MATCHES_TO_WIN_ID, 1)]
        [TestCase(1, 5)]
        [TestCase(SELECTION_TIME_LIMIT_ID, 30)]
        public void RegisteredSettingsExposeDefaultsBeforeAnyWrite(int id, int expected)
        {
            assertValue(MatchSetting.CreateDefault(), getDefinition(id), expected);
        }

        [Test]
        public void UpdatingAndResettingPreserveEarlierSnapshots()
        {
            MatchSetting original = MatchSetting.CreateDefault();
            MatchSettingDefinition<int> wins = getDefinition(MATCHES_TO_WIN_ID);

            Assert.That(original.TrySetValue(wins, 2, out MatchSetting updated), Is.True);
            Assert.That(updated.TrySetValue(wins, 1, out MatchSetting reset), Is.True);

            assertValue(original, wins, 1);
            assertValue(updated, wins, 2);
            assertValue(reset, wins, 1);
        }

        [TestCase(MATCHES_TO_WIN_ID, 2, 4)]
        [TestCase(SELECTION_TIME_LIMIT_ID, 35, 36)]
        public void InvalidChangeReturnsOriginalSnapshot(int id, int accepted, int rejected)
        {
            MatchSettingDefinition<int> definition = getDefinition(id);
            Assert.That(MatchSetting.CreateDefault().TrySetValue(definition, accepted, out MatchSetting current), Is.True);

            Assert.That(current.TrySetValue(definition, rejected, out MatchSetting result), Is.False);
            Assert.That(result, Is.SameAs(current));
            assertValue(current, definition, accepted);
        }

        [Test]
        public void ReapplyingCurrentValueReusesSnapshot()
        {
            MatchSetting original = MatchSetting.CreateDefault();
            MatchSettingDefinition<int> wins = getDefinition(MATCHES_TO_WIN_ID);
            Assert.That(original.TrySetValue(wins, 2, out MatchSetting updated), Is.True);
            Assert.That(updated.TrySetValue(wins, 2, out MatchSetting result), Is.True);
            Assert.That(result, Is.SameAs(updated));
        }

        [Test]
        public void MatchingIdAloneDoesNotAuthorizeADefinition()
        {
            MatchSetting setting = MatchSetting.CreateDefault();
            MatchSettingDefinition<int> registered = getDefinition(MATCHES_TO_WIN_ID);
            MatchSettingDefinition<int> unregistered = MatchSettingDefinition.Int(
                registered.GetId(), registered.GetLabelKey(), registered.GetDefaultValue(), value => true);

            Assert.That(setting.TryGetValue(unregistered, out _), Is.False);
            Assert.That(setting.TrySetValue(unregistered, 2, out MatchSetting result), Is.False);
            Assert.That(result, Is.SameAs(setting));
            assertValue(setting, registered, 1);
        }

        private static MatchSettingDefinition<int> getDefinition(int id)
        {
            Assert.That(MatchSettingCatalog.TryGetDefinition<int>(id, out var definition), Is.True);
            return definition;
        }

        private static void assertValue(MatchSetting setting, MatchSettingDefinition<int> definition, int expected)
        {
            Assert.That(setting.TryGetValue(definition, out int actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
        }
    }
}
