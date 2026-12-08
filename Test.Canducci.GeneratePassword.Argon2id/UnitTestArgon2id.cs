
using Canducci.GeneratePassword.Argon2id;
using NUnit.Framework;

namespace Test.Canducci.GeneratePassword.Argon2id
{
    [TestFixture]
    public class UnitTestArgon2id
    {
        [Test]
        public void TestArgon2idConfigurationDefaults()
        {
            Argon2idConfiguration configuration = new Argon2idConfiguration();

            Assert.That(configuration.IterationCount, Is.EqualTo(Argon2idConfiguration.DefaultIterationCount));
            Assert.That(configuration.MemorySizeKb, Is.EqualTo(Argon2idConfiguration.DefaultMemorySizeKb));
            Assert.That(configuration.DegreeOfParallelism, Is.EqualTo(Argon2idConfiguration.DefaultDegreeOfParallelism));
            Assert.That(configuration.SaltBytesLength, Is.EqualTo(Argon2idConfiguration.DefaultSaltBytesLength));
            Assert.That(configuration.HashBytesLength, Is.EqualTo(Argon2idConfiguration.DefaultHashBytesLength));
        }

        [Test]
        public void TestArgon2idHashAndValid()
        {
            IArgon2idPasswordHasher hasher = new Argon2idPasswordHasher(new Argon2idConfiguration());

            IArgon2idValue value = hasher.Hash("abc@123");

            Assert.That(hasher.Valid("abc@123", value), Is.True);
            Assert.That(hasher.Valid("other", value), Is.False);
        }

        [Test]
        public void TestArgon2idEncodedHashAndValid()
        {
            IArgon2idPasswordHasher hasher = new Argon2idPasswordHasher(new Argon2idConfiguration());

            string encoded = hasher.HashEncoded("abc@123");

            Assert.That(hasher.ValidEncoded("abc@123", encoded), Is.True);
            Assert.That(hasher.ValidEncoded("other", encoded), Is.False);
        }
    }
}
