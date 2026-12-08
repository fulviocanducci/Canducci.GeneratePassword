
using Canducci.GeneratePassword.Argon2id;
using NUnit.Framework;
using System;

namespace Test.Canducci.GeneratePassword.Argon2id
{
    [TestFixture]
    public class UnitTestPasswordVerification
    {
        private const string Password = "MyPassword@123";

        private Argon2idConfiguration Configuration;
        private Argon2idPasswordHasher Hasher;

        [SetUp]
        public void SetUp()
        {
            Configuration = new Argon2idConfiguration();
            Hasher = new Argon2idPasswordHasher(Configuration);
        }

        [Test]
        public void Verify_WithValidPasswordAndCurrentConfiguration_ShouldReturnVerifiedWithoutRehash()
        {
            string encoded = Hasher.HashEncoded(Password);

            PasswordVerificationResult result = Hasher.Verify(Password, encoded);

            Assert.That(result.Verified, Is.True);
            Assert.That(result.NeedsRehash, Is.False);
        }

        [Test]
        public void Verify_WithInvalidPassword_ShouldReturnNotVerified()
        {
            string encoded = Hasher.HashEncoded(Password);

            PasswordVerificationResult result = Hasher.Verify("WrongPassword", encoded);

            Assert.That(result.Verified, Is.False);
            Assert.That(result.NeedsRehash, Is.False);
        }

        [Test]
        public void Verify_WithInvalidEncodedValue_ShouldReturnNotVerified()
        {
            PasswordVerificationResult result = Hasher.Verify(Password, "invalid-hash");

            Assert.That(result.Verified, Is.False);
            Assert.That(result.NeedsRehash, Is.False);
        }

        [Test]
        public void Verify_WithOldConfiguration_ShouldReturnVerifiedAndNeedsRehash()
        {
            Argon2idConfiguration oldConfiguration = new Argon2idConfiguration(
                2,
                32768,
                1,
                16,
                32);

            Argon2idPasswordHasher oldHasher = new Argon2idPasswordHasher(oldConfiguration);

            string encoded = oldHasher.HashEncoded(Password);

            PasswordVerificationResult result = Hasher.Verify(Password, encoded);

            Assert.That(result.Verified, Is.True);
            Assert.That(result.NeedsRehash, Is.True);
        }

        [Test]
        public void NeedsRehash_WithCurrentConfiguration_ShouldReturnFalse()
        {
            string encoded = Hasher.HashEncoded(Password);

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.False);
        }

        [Test]
        public void NeedsRehash_WithLowerIterationCount_ShouldReturnTrue()
        {
            Argon2idConfiguration oldConfiguration = new Argon2idConfiguration(
                2,
                65536,
                2,
                16,
                32);

            Argon2idPasswordHasher oldHasher = new Argon2idPasswordHasher(oldConfiguration);

            string encoded = oldHasher.HashEncoded(Password);

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.True);
        }

        [Test]
        public void NeedsRehash_WithLowerMemorySize_ShouldReturnTrue()
        {
            Argon2idConfiguration oldConfiguration = new Argon2idConfiguration(
                3,
                32768,
                2,
                16,
                32);

            Argon2idPasswordHasher oldHasher = new Argon2idPasswordHasher(oldConfiguration);

            string encoded = oldHasher.HashEncoded(Password);

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.True);
        }

        [Test]
        public void NeedsRehash_WithLowerDegreeOfParallelism_ShouldReturnTrue()
        {
            Argon2idConfiguration oldConfiguration = new Argon2idConfiguration(
                3,
                65536,
                1,
                16,
                32);

            Argon2idPasswordHasher oldHasher = new Argon2idPasswordHasher(oldConfiguration);

            string encoded = oldHasher.HashEncoded(Password);

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.True);
        }

        [Test]
        public void NeedsRehash_WithStrongerParameters_ShouldReturnFalse()
        {
            Argon2idConfiguration strongerConfiguration = new Argon2idConfiguration(
                4,
                131072,
                4,
                16,
                32);

            Argon2idPasswordHasher strongerHasher = new Argon2idPasswordHasher(strongerConfiguration);

            string encoded = strongerHasher.HashEncoded(Password);

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.False);
        }

        [Test]
        public void NeedsRehash_WithInvalidEncodedValue_ShouldReturnTrue()
        {
            bool result = Hasher.NeedsRehash("invalid-hash");

            Assert.That(result, Is.True);
        }

        [Test]
        public void NeedsRehash_WithInvalidParameters_ShouldReturnTrue()
        {
            string encoded = string.Join(
                "$",
                Argon2idValue.FormatVersion,
                0,
                65536,
                2,
                Convert.ToBase64String(new byte[16]),
                Convert.ToBase64String(new byte[32]));

            bool result = Hasher.NeedsRehash(encoded);

            Assert.That(result, Is.True);
        }
    }
}
