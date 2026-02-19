using FluentValidation;
using insure_truecaller.Models;

namespace insure_truecaller.Validators
{
    public class PolicyRequestValidator : AbstractValidator<PolicyRequest>
    {
        public PolicyRequestValidator()
        {
            CascadeMode = CascadeMode.Continue; // Validate all fields at once

            // RequestType must always exist
            RuleFor(x => x.RequestType)
                .NotEmpty().WithMessage("requestType is required")
                .Must(x => x.ToUpper() == "ENROLLMENT" ||
                           x.ToUpper() == "CANCELLATION" ||
                           x.ToUpper() == "ENDORSEMENT")
                .WithMessage("Invalid requestType. Must be ENROLLMENT, CANCELLATION, or ENDORSEMENT");



            When(x => x.RequestType?.ToUpper() == "ENROLLMENT", () =>
            {
                RuleFor(x => x.CustomerId)
                    .NotEmpty().WithMessage("customerId is required")
                    .Matches(@"^CID\d+$").WithMessage("customerId must start with 'CID' followed by numbers");

                RuleFor(x => x.FirstName)
                    .NotEmpty().WithMessage("firstName is required");

                RuleFor(x => x.LastName)
                    .NotEmpty().WithMessage("lastName is required");

                RuleFor(x => x.Phone_Number)
                    .NotEmpty().WithMessage("phone_number is required")
                    .Matches(@"^91[6-9][0-9]{9}$").WithMessage("Invalid mobile number. Must start with 91 and 10 digits");

                RuleFor(x => x.Email)
                    .NotEmpty().WithMessage("email is required")
                    .EmailAddress().WithMessage("Invalid email format");

                RuleFor(x => x.Insurance_Product)
                    .NotEmpty().WithMessage("insurance_product is required")
                    .Must(p => new[] { "Yearly", "Monthly" }.Contains(p, System.StringComparer.OrdinalIgnoreCase))
                    .WithMessage("insurance_product must be either 'Yearly' or 'Monthly'");
            });



            When(x => x.RequestType?.ToUpper() == "CANCELLATION", () =>
            {
                RuleFor(x => x.Phone_Number)
                    .NotEmpty().WithMessage("phone_number is required")
                    .Matches(@"^91[6-9][0-9]{9}$").WithMessage("Invalid mobile number. Must start with 91 and 10 digits");

                RuleFor(x => x.Insurance_Product)
                    .NotEmpty().WithMessage("insurance_product is required")
                    .Must(p => new[] { "Yearly", "Monthly" }.Contains(p, System.StringComparer.OrdinalIgnoreCase))
                    .WithMessage("insurance_product must be either 'Yearly' or 'Monthly'");
            });



            When(x => x.RequestType?.ToUpper() == "ENDORSEMENT", () =>
            {
                RuleFor(x => x.Phone_Number)
                    .NotEmpty().WithMessage("phone_number is required")
                    .Matches(@"^91[6-9][0-9]{9}$")
                    .WithMessage("Invalid mobile number. Must start with 91 and 10 digits");

           
                RuleFor(x => x.New_Phone_Number)
                    .Matches(@"^91[6-9][0-9]{9}$")
                    .WithMessage("Invalid new_mobile number. Must start with 91 and 10 digits")
                    .When(x => !string.IsNullOrWhiteSpace(x.New_Phone_Number));

             
                RuleFor(x => x.Insurance_Product)
                    .NotEmpty().WithMessage("insurance_product is required when new_phone_number is not provided")
                    .When(x => string.IsNullOrWhiteSpace(x.New_Phone_Number));

              
                RuleFor(x => x.Insurance_Product)
                    .Must(p => new[] { "Yearly", "Monthly" }
                    .Contains(p, StringComparer.OrdinalIgnoreCase))
                    .WithMessage("insurance_product must be either 'Yearly' or 'Monthly'")
                    .When(x => !string.IsNullOrWhiteSpace(x.Insurance_Product));
            });


        }
    }
}
