using insure_truecaller.Models;

public static class PolicyRequestMapper
{
    public static readonly string[] AllowedJsonKeys = new[]
    {
        "customerId", "customer_id", "customer_Id",
        "firstName", "first_Name",
        "lastName", "last_Name",
        "phone_number", "phoneNumber",
        "new_phone_number", "newPhoneNumber",
        "email",
        "insurance_product", "insuranceProduct",
        "requestType"
    };

    public static readonly Dictionary<string, string> PropertyMap = new()
    {
        { "CustomerId", "customerId" },
        { "FirstName", "firstName" },
        { "LastName", "lastName" },
        { "Phone_Number", "phone_number" },
        { "New_Phone_Number", "new_phone_number" },
        { "Email", "email" },
        { "Insurance_Product", "insurance_product" },
        { "RequestType", "requestType" }
    };

    public static PolicyRequest Map(string requestType, Dictionary<string, object> body)
    {
        string Get(params string[] keys)
        {
            foreach (var key in keys)
            {
                if (body.TryGetValue(key, out var value) && value != null)
                    return value.ToString();
            }
            return null;
        }

        return new PolicyRequest
        {
            RequestType = requestType,
            CustomerId = Get("customerId", "customer_id", "customer_Id"),
            FirstName = Get("firstName", "first_Name"),
            LastName = Get("lastName", "last_Name"),
            Phone_Number = Get("phone_number", "phoneNumber"),
            New_Phone_Number = Get("new_phone_number", "newPhoneNumber"),
            Email = Get("email"),
            Insurance_Product = Get("insurance_product", "insuranceProduct")
        };
    }
}
