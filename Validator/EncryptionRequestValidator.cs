

namespace insure_truecaller.Validators
{
    public static class EncryptionRequestValidator
    {
        public static void ValidateEncryptRequest(object json)
        {
            if (json == null)
                throw new ArgumentException("Request body cannot be null");
        }

        public static void ValidateDecryptRequest(string payload, string iv)
        {
            if (string.IsNullOrWhiteSpace(payload))
                throw new ArgumentException("Payload is required");

            if (string.IsNullOrWhiteSpace(iv))
                throw new ArgumentException("IV is required");
        }
    }
}
