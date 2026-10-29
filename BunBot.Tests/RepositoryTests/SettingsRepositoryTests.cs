using BunBot.Data.Repositories.Interfaces;

namespace BunBot.Tests.RepositoryTests
{
    public class SettingsRepositoryTest
    {
        private readonly ISettingsRepository _settingsRepository;

        public SettingsRepositoryTest()
        {
            //var services = new ServiceCollection();
            //_settingsRepository = new SettingsRepository();
        }

        [Fact]
        public async Task TestGetValueAsync()
        {
            string testKey = "Theme";
            string testValue = "Light";
            // Set the value
            await _settingsRepository.SetValueAsync(testKey, testValue);
            // Get the value
            var retrievedValue = await _settingsRepository.GetValueAsync(testKey);
            // Assert that the retrieved value matches the set value
            Assert.Equal(testValue, retrievedValue);

        }
    }
}
