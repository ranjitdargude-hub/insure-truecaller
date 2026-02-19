namespace insure_truecaller.Models
{
    public class PolicyRequest
    {
        public string RequestType { get; set; }

        public string CustomerId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }

        public string Phone_Number { get; set; }
        public string New_Phone_Number { get; set; }

        public string Insurance_Product { get; set; }
    }
}
