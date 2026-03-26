using PMS.Playwright.Tests.Fixtures;

namespace PMS.Playwright.Tests.Tests;

[CollectionDefinition("PmsE2E")]
public class PmsE2ECollection : ICollectionFixture<PmsFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}
