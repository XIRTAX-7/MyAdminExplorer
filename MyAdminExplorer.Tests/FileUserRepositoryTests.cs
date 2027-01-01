using System;
using System.IO;
using FluentAssertions;
using MyAdminExplorer.Services;
using Xunit;

namespace MyAdminExplorer.Tests
{
    public class FileUserRepositoryTests : IDisposable
    {
        private readonly string _tempFile;

        public FileUserRepositoryTests()
        {
            _tempFile = Path.Combine(Path.GetTempPath(), "users_" + Guid.NewGuid() + ".txt");
        }

        public void Dispose()
        {
            if (File.Exists(_tempFile))
            {
                File.Delete(_tempFile);
            }
        }

        [Fact]
        public void TryParseLine_ParsesValidRecord()
        {
            var line = "john|hash|0|true|2024-01-01|2024-12-31|8|18|Windows?Program Files";

            var user = FileUserRepository.TryParseLine(line);

            user.Should().NotBeNull();
            user.Login.Should().Be("john");
            user.Password.Should().Be("hash");
            user.Role.Should().Be(0);
            user.Even.Should().BeTrue();
            user.FromTime.Should().Be(8);
            user.ToTime.Should().Be(18);
            user.ForbiddenList.Should().BeEquivalentTo("Windows", "Program Files");
        }

        [Fact]
        public void LoadAll_ReturnsEmpty_WhenFileMissing()
        {
            var repository = new FileUserRepository(_tempFile);

            repository.LoadAll().Should().BeEmpty();
        }

        [Fact]
        public void LoadAll_RejectsBrokenLinesToPreventDataLoss()
        {
            File.WriteAllLines(_tempFile, new[]
            {
                "broken-line",
                "valid|hash|0|true|2024-01-01|2024-12-31|0|24|"
            });

            var repository = new FileUserRepository(_tempFile);
            Assert.Throws<InvalidDataException>(() => repository.LoadAll());
        }

        [Fact]
        public void LoadAll_ReadsLegacyDatesAndKeepsSourceIntact()
        {
            const string line = "demo|hash|0|true|06/01/2024 00:00:00|06/30/2024|0|24|Архив?Windows";
            File.WriteAllText(_tempFile, line, System.Text.Encoding.UTF8);
            var original = File.ReadAllBytes(_tempFile);

            var user = Assert.Single(new FileUserRepository(_tempFile).LoadAll());

            user.From.Should().Be(new DateTime(2024, 6, 1));
            user.To.Should().Be(new DateTime(2024, 6, 30));
            user.ForbiddenList.Should().Equal("Архив", "Windows");
            File.ReadAllBytes(_tempFile).Should().Equal(original);
        }

        [Fact]
        public void LoadAll_RejectsInvalidUtf8EvenAfterBom()
        {
            File.WriteAllBytes(_tempFile, [0xEF, 0xBB, 0xBF, 0xFF]);
            Assert.Throws<InvalidDataException>(() => new FileUserRepository(_tempFile).LoadAll())
                .InnerException.Should().BeOfType<System.Text.DecoderFallbackException>();
        }
    }
}
