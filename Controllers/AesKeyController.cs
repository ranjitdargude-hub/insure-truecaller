using insure_truecaller.Helpers;
using insure_truecaller.Models;
using insure_truecaller.Validators;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;

namespace insure_truecaller.Controllers
{
    [ApiController]
    [Route("insurance")]
    public class AesKeyController : ControllerBase
    {

        private readonly string _secretKey;

        private readonly string _policyrequestUrl;

        private readonly string _enrollinfoUrl;


        private readonly string _policyODataUrl;


        private readonly ILogger<AesKeyController> _logger;

        public AesKeyController(IOptions<Extensions.TruecallerIntegrationSettings> options,ILogger<AesKeyController> logger)
        {

            _secretKey = options.Value.SecretKey;
            _enrollinfoUrl = options.Value.EnrollmentInfoUrl;
            _policyrequestUrl = options.Value.PolicyRequestUrl;
            _policyODataUrl = options.Value.PolicyODataUrl;
            _logger = logger;
        }



        [HttpPost("EnrollInfo")]
        public async Task<IActionResult> EnrollInfo([FromQuery] string payload, [FromQuery] string iv)
        {
            try
            {
                EncryptionRequestValidator.ValidateDecryptRequest(payload, iv);

                var decryptedJson = AesCryptoHelper.Decrypt(payload, iv, _secretKey);
                var decryptedData =
                    JsonSerializer.Deserialize<Dictionary<string, object>>(decryptedJson);

                var authHeader = Request.Headers["Authorization"].ToString();
                if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
                    return Unauthorized(new { error = "Bearer token is missing" });

                var token = authHeader.Substring("Bearer ".Length).Trim();

                var response = await CallEnrollmentInfoApiAsync(decryptedData, token);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EnrollmentInfo failed");
                return BadRequest(new { error = ex.Message });
            }
        }




        [HttpPost("encrypt")]
        public IActionResult Encrypt([FromBody] object json)
        {
            try
            {
                EncryptionRequestValidator.ValidateEncryptRequest(json);
                var jsonString = JsonSerializer.Serialize(json);
                return Ok(AesCryptoHelper.Encrypt(jsonString, _secretKey));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Encryption failed");
                return BadRequest(new { error = ex.Message });
            }
        }



        [HttpPost("decrypt")]
        public IActionResult Decrypt([FromBody] CipherPayload request)
        {
            try
            {
                var result = AesCryptoHelper.Decrypt(request.Payload, request.IV,_secretKey);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Decryption failed");
                return BadRequest(ex.Message);
            }
        }



        [HttpPost("enrollment")]
        public async Task<IActionResult> Enrollment( [FromQuery] string payload, [FromQuery] string iv )
        {
            return await HandlePolicyRequest(payload, iv, "ENROLLMENT");
        }

  

        [HttpPost("cancellation")]
        public async Task<IActionResult> Cancellation( [FromQuery] string payload, [FromQuery] string iv )
        {
            return await HandlePolicyRequest(payload, iv, "CANCELLATION");
        }



        [HttpPost("endorsement")]
        public async Task<IActionResult> Endorsements( [FromQuery] string payload, [FromQuery] string iv )
        {
            return await HandlePolicyRequest(payload, iv, "ENDORSEMENT");
        }



        [HttpPost("phonedetails")]
        public async Task<IActionResult> GetPhoneDetails([FromQuery] string payload, [FromQuery] string iv)
        {
            try
            {
                EncryptionRequestValidator.ValidateDecryptRequest(payload, iv);

                var decryptedJson = AesCryptoHelper.Decrypt(payload, iv, _secretKey);

                var decryptedData =
                    JsonSerializer.Deserialize<Dictionary<string, object>>(decryptedJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (decryptedData == null ||
                    !decryptedData.TryGetValue("phone_number", out var phoneObj))
                {
                    return BadRequest("Phone number missing");
                }

                var phoneNumber = phoneObj?.ToString();

                var authHeader = Request.Headers["Authorization"].ToString();

                if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
                    return Unauthorized("Bearer token missing");

                var token = authHeader.Substring("Bearer ".Length).Trim();

                var result = await GetCustomerIdFromPhoneAsync(phoneNumber, token);

                if (result == null)
                    return NotFound("No policy found");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Phone lookup failed");
                return BadRequest(ex.Message);
            }
        }




        private async Task<string> GetCustomerIdFromPhoneAsync(string phoneNumber, string token)
        {
            using var client = new HttpClient();

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var url = $"{_policyODataUrl}" +$"?$filter=PolicyHolder/ContactDetails/any(cd:" +
                $"cd/Value eq '{phoneNumber}' and cd/ContactDetailType/Name eq 'Mobile')" +
                $"&$expand=ExtendedProperties($select=Value;$expand=PropertySchema($select=Name))";

            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return null;

            var body = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(body);

            var root = document.RootElement;

            if (!root.TryGetProperty("value", out var policies))
                return null;

            foreach (var policy in policies.EnumerateArray())
            {
                if (!policy.TryGetProperty("ExtendedProperties", out var props))
                    continue;

                foreach (var prop in props.EnumerateArray())
                {
                    var schemaName = prop
                        .GetProperty("PropertySchema")
                        .GetProperty("Name")
                        .GetString();

                    if (schemaName == "CUSTOMER_ID")
                    {
                        return prop.GetProperty("Value").GetString();
                    }
                }
            }

            return null;
        }

        private async Task<IActionResult> HandlePolicyRequest(string payload, string iv, string requestType)
        {
            try
            {
               
                EncryptionRequestValidator.ValidateDecryptRequest(payload, iv);

               
                var decryptedJson = AesCryptoHelper.Decrypt(payload, iv, _secretKey);

                if (string.IsNullOrWhiteSpace(decryptedJson))
                {
                    return BadRequest(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Decryption returned empty payload" }
                }
                    });
                }

                Dictionary<string, object>? requestBody;

             
                try
                {
                    requestBody = JsonSerializer.Deserialize<Dictionary<string, object>>(
                        decryptedJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                    );
                }
                catch (JsonException)
                {
                    return BadRequest(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Invalid JSON format after decryption" }
                }
                    });
                }

                if (requestBody == null)
                {
                    return BadRequest(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Invalid request body" }
                }
                    });
                }

         
                var extraKeys = requestBody.Keys
                    .Where(k => !PolicyRequestMapper.AllowedJsonKeys.Contains(k))
                    .ToList();

                if (extraKeys.Any())
                {
                    var extraErrors = extraKeys.Select(k =>
                        new { field = k, message = "Invalid field in request" });

                    return BadRequest(new { errors = extraErrors });
                }

                
                var policyRequest = PolicyRequestMapper.Map(requestType, requestBody);


                var validator = new PolicyRequestValidator();
                var validationResult = await validator.ValidateAsync(policyRequest);

                if (!validationResult.IsValid)
                {
                    var errors = validationResult.Errors.Select(e => new
                    {
                        field = PolicyRequestMapper.PropertyMap.ContainsKey(e.PropertyName)
                                ? PolicyRequestMapper.PropertyMap[e.PropertyName]
                                : e.PropertyName,
                        message = e.ErrorMessage
                    });

                    return BadRequest(new { errors });
                }

                string cId = policyRequest.CustomerId;
                string phoneNumber = policyRequest.Phone_Number;

                var authHeader = Request.Headers["Authorization"].ToString();

                if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
                {
                    return Unauthorized(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Bearer token is missing" }
                }
                    });
                }

                var token = authHeader.Substring("Bearer ".Length).Trim();

               
                if (string.Equals(requestType, "Enrollment", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(cId))
                    {
                        return BadRequest(new
                        {
                            errors = new[]
                            {
                        new { field = "customerId", message = "customer_id is required for Enrollment" }
                    }
                        });
                    }
                }
                else
                {
                    if (string.IsNullOrEmpty(cId))
                    {
                        if (string.IsNullOrEmpty(phoneNumber))
                        {
                            return BadRequest(new
                            {
                                errors = new[]
                                {
                            new { field = "phone_number", message = "phone_number is required to fetch customer_id" }
                        }
                            });
                        }

                        cId = await GetCustomerIdFromPhoneAsync(phoneNumber, token);

                        if (string.IsNullOrEmpty(cId))
                        {
                            return BadRequest(new
                            {
                                errors = new[]
                                {
                            new { field = "phone_number", message = "Unable to fetch customer_id from phone_number" }
                        }
                            });
                        }
                    }
                }

               
                var finalRequest = new
                {
                    RequestType = requestType,
                    RequestBody = requestBody,
                    CorrelationId = cId
                };

                var response = await CallPolicyRequestApiAsync(finalRequest, token);

                if (response == null)
                {
                    return BadRequest(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Empty response from policy API" }
                }
                    });
                }

        
                try
                {
                    using var document = JsonDocument.Parse(response.ToString());

                    var root = document.RootElement;

                    return Ok(new
                    {
                        transactionId = root.TryGetProperty("RequestNo", out var reqNo)
                                        ? reqNo.GetString()
                                        : null,
                        customerId = cId
                    });
                }
                catch
                {
                    return BadRequest(new
                    {
                        errors = new[]
                        {
                    new { field = "", message = "Policy API returned invalid JSON" }
                }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{requestType} request failed");

                return BadRequest(new
                {
                    errors = new[]
                    {
                new { field = "", message = ex.Message }
            }
                });
            }
        }


    

        private async Task<object> CallEnrollmentInfoApiAsync(object request, string token)
        {
            using var client = new HttpClient();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await client.PostAsJsonAsync(_enrollinfoUrl, request);
            var body = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<object>(body);
        }


        private async Task<object> CallPolicyRequestApiAsync(object request, string token)
        {
            using var client = new HttpClient();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await client.PostAsJsonAsync(_policyrequestUrl, request);

            var body = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<object>(body);
        }
    }
}

