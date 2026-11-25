using AxExtend.Interface;
using AxiDataPackages.Services.Helpers;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog.Core;
using StackExchange.Redis;

namespace AxiDataPackages.References
{
    public class AxRedisService
    {
        private readonly IAxExtend _axExtend;
        private readonly ILogger<AxRedisService> _logger;

        public AxRedisService(
            IAxExtend axExtend,
            ILogger<AxRedisService> logger)
        {
            _axExtend = axExtend;
            _logger = logger;
        }

        public async Task<(bool IsSuccess,string ARM_TOKEN,string ARM_SessionID)> GetRedisValue(string appName, string keyName)
        {
            try
            {
                _logger.LogInformation(
                    "GetRedisValue Started : AppName = {appName}, KeyName = {keyName}",
                    appName, keyName);

                if (string.IsNullOrWhiteSpace(appName))
                    throw new ArgumentException("AppName is Invalid");

                if (string.IsNullOrWhiteSpace(keyName))
                    throw new ArgumentException("Redis KeyName is Invalid");

                _logger.LogInformation("Opening Redis Connection");

                bool redisConnected =
                    await _axExtend.OpenRedisConnectionAsync(appName);

                _logger.LogInformation(
                    "Redis Connection Result : {result}", redisConnected);

                if (!redisConnected)
                {
                    _logger.LogWarning("Redis Connection Failed");

                    //throw new Exception("Redis Connection Failed");

                    return (false, "", "");
                }

                _logger.LogInformation("Getting Redis Instance");

                var redisCache = await _axExtend.GetRedis();

                _logger.LogInformation(
                    "Retrieving Redis Hash Values for Key : {keyName}",
                    keyName);

                HashEntry[] hashEntries =
                    await redisCache.HashGetAllAsync(keyName);

                if (hashEntries.Length == 0)
                {
                    _logger.LogWarning(
                        "No Redis Hash Values Found for Key : {keyName}",
                        keyName);

                    // throw new Exception("Redis Key Not Found");
                    return (false, "", "");
                }

                var globalVarsEntry = hashEntries.FirstOrDefault(
                                       x => x.Name == "GLOBALVARS");

                if (globalVarsEntry.Equals(default(HashEntry)))
                {
                    _logger.LogWarning("GLOBALVARS not found in Redis Hash");
                    return (false, "", "");
                }

                string globalVarsJson = globalVarsEntry.Value.ToString();

                JObject globalVars = JObject.Parse(globalVarsJson);

                //string? armToken = hashEntries
                //    .FirstOrDefault(x => x.Name == "ARM_Token")
                //    .Value.ToString();

                //string? armSessionId = hashEntries
                //    .FirstOrDefault(x => x.Name == "ARM_SessionId")
                //    .Value.ToString();

                string? armToken = globalVars["ARM_Token"]?.ToString();
                string? armSessionId = globalVars["ARM_SessionId"]?.ToString();

                if (string.IsNullOrEmpty(armToken) ||
                    string.IsNullOrEmpty(armSessionId))
                {
                    _logger.LogError(
                        "ARM_Token or ARM_SessionId is missing in Redis Hash : {keyName}",
                        keyName);

                    //throw new Exception(
                    //    "ARM_Token or ARM_SessionId not found in Redis");

                    return (false, "", "");
                }
                else
                {
                    _logger.LogInformation(
                        "ARM_Token and ARM_SessionId Retrieved Successfully");

                    _logger.LogInformation("GetRedisValue Completed");

                    return (true, armToken, armSessionId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "GetRedisValue Failed for Key : {keyName}", keyName);

                _logger.LogError(ex,"Redis retrieval failed for Key : {keyName}. Falling back to Sign-in API.",keyName);

                return (false, "", "");
            }
        }
    }
}

