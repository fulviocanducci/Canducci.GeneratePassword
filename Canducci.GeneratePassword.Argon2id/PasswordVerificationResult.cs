namespace Canducci.GeneratePassword.Argon2id
{
    public class PasswordVerificationResult
    {
        public PasswordVerificationResult(bool verified, bool needsRehash)
        {
            Verified = verified;
            NeedsRehash = needsRehash;
        }

        public bool Verified { get; }
        public bool NeedsRehash { get; }
    }
}
