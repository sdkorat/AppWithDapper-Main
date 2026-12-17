using BackendApi.Models;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Dialogflow.V2;
using Grpc.Auth;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

public class ChatBotService
{
    //private static string projectId = "newagent-naac";//original
    private static string projectId = "newagent-jaan";
    private static string sessionId = "18598745";
    private static string languageCode = "en";

    public static async Task<string> GetModelResponse(ChatRequest userQuery)
    {
        try
        {
            var credential = GoogleCredential.FromFile(@"D:/Sahil/sahil/AppWithDapper/newagent-naac-9ce3ad71e16b.json")
                .CreateScoped(new[] { "https://www.googleapis.com/auth/cloud-platform" });

            var sessionClient = await new SessionsClientBuilder
            {
                ChannelCredentials = credential.ToChannelCredentials()
            }.BuildAsync();

            var session = SessionName.FromProjectSession(projectId, sessionId);

            var textInput = new TextInput
            {
                Text = userQuery.Message,
                LanguageCode = languageCode
            };

            var queryInput = new QueryInput
            {
                Text = textInput
            };

            //var response = await sessionClient.DetectIntentAsync(session, queryInput);

            //return response.QueryResult.FulfillmentText;
            return "Ok";
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }
}
