using UnityEngine;
using System.Collections;
using System.Text;
using UnityEngine.Networking;

public class LLMClient : MonoBehaviour
{
    [Header("OpenRouter Settings")]
    public string apiKey = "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";
    private string endpoint = "https://openrouter.ai/api/v1/chat/completions";

    [Header("UI References")]
    public TMPro.TMP_InputField inputField;
    public TMPro.TMP_Text responseText;

   

    public void SendUserQuery()
    {
        Debug.Log("BUTTON CLICKED");
        if (inputField == null)
        {
            Debug.LogError("❌ InputField not assigned.");
            return;
        }

        string userQuery = inputField.text;

        if (string.IsNullOrEmpty(userQuery))
        {
            Debug.Log("❌ Empty query.");
            return;
        }

        Debug.Log("🔥 LLM PIPELINE STARTED 🔥");

        if(responseText != null)
            responseText.text = "Thinking (LLM)...";

        StartCoroutine(SendRequest(userQuery));
    }

    IEnumerator GenerateNaturalAnswer(string question, string computedResult)
    {
        string jsonBody =
        @"{
            ""model"": ""arcee-ai/trinity-large-preview:free"",
            ""messages"": [
            {
                ""role"": ""system"",
                ""content"": ""You explain geometry results to users in short natural sentences.""
            },
            {
                ""role"": ""user"",
                ""content"": ""User asked: " + question + @" . Computed result: " + computedResult + @" . Respond naturally in one short sentence.""
            }
            ]
        }";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        UnityWebRequest request = new UnityWebRequest(endpoint, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            LLMResponse parsed = JsonUtility.FromJson<LLMResponse>(request.downloadHandler.text);

            string naturalAnswer = parsed.choices[0].message.content.Trim();

            responseText.text = naturalAnswer;
        }
        else
        {
            responseText.text = computedResult;
        }
    }

    IEnumerator SendRequest(string userQuery)
    {
        string jsonBody =
        @"{
            ""model"": ""arcee-ai/trinity-large-preview:free"",
            ""messages"": [
                {
                    ""role"": ""system"",
                    ""content"": ""You are a geometry intent extractor. Return ONLY valid minified JSON. Supported intents: volume, surface_area, dimensions, fit. For fit include: {\""intent\"":\""fit\"",\""box\"":[x,y,z]}.""
                },
                {
                    ""role"": ""user"",
                    ""content"": """ + userQuery + @"""
                }
            ]
        }";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        UnityWebRequest request = new UnityWebRequest(endpoint, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);
        request.SetRequestHeader("HTTP-Referer", "http://localhost");
        request.SetRequestHeader("X-Title", "UnityGeometryProject");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("❌ LLM Error: " + request.error);
            Debug.LogError(request.downloadHandler.text);

            if (responseText != null)
                responseText.text = "LLM Error.";

            yield break;
        }

        Debug.Log("🔥 LLM RESPONSE RECEIVED 🔥");

        string raw = request.downloadHandler.text;

        LLMResponse parsed =
            JsonUtility.FromJson<LLMResponse>(raw);

        if (parsed == null || parsed.choices == null || parsed.choices.Length == 0)
        {
            Debug.LogError("❌ Failed to parse LLM response.");
            if (responseText != null)
                responseText.text = "LLM Parse Error.";
            yield break;
        }

        string content = parsed.choices[0].message.content.Trim();

        Debug.Log("🔥 LLM JSON CONTENT:");
        Debug.Log(content);

        IntentData intentData =
            JsonUtility.FromJson<IntentData>(content);

        if (intentData == null)
        {
            Debug.LogError("❌ Intent parsing failed.");
            if (responseText != null)
                responseText.text = "Intent Parse Error.";
            yield break;
        }

        if (ObjectSelector.selectedObject == null)
        {
            Debug.Log("⚠ No object selected.");
            if (responseText != null)
                responseText.text = "Please select an object first.";
            yield break;
        }

        GeometryAnalyzer ga = ObjectSelector.selectedObject;
        string finalAnswer = "";

        switch (intentData.intent)
        {
            case "volume":
                finalAnswer = "Volume is " + ga.GetVolume();
                break;

            case "surface_area":
                finalAnswer = "Surface area is " + ga.GetSurfaceArea();
                break;

            case "dimensions":
                finalAnswer = "Dimensions are " + ga.GetDimensions();
                break;

            case "fit":
                if (intentData.box != null && intentData.box.Length == 3)
                {
                    Vector3 boxSize = new Vector3(
                        intentData.box[0],
                        intentData.box[1],
                        intentData.box[2]
                    );

                    string fitResult = ga.CheckFit(boxSize);
                    string boxDesc = intentData.box[0] + " x " + intentData.box[1] + " x " + intentData.box[2];

                    switch (fitResult)
                    {
                        case "obj_in_box":
                            finalAnswer = "Yes, the object fits inside a " + boxDesc + " box.";
                            break;
                        case "box_in_obj":
                            finalAnswer = "No, the object does not fit in the " + boxDesc + " box. In fact, the box is smaller and would fit inside the object instead.";
                            break;
                        default:
                            finalAnswer = "Neither fits inside the other. The dimensions are mismatched on one or more axes between the object and the " + boxDesc + " box.";
                            break;
                    }
                }
                else
                {
                    finalAnswer = "Invalid box dimensions.";
                }
                break;

            default:
                finalAnswer = "Unknown intent.";
                break;
        }
        StartCoroutine(GenerateNaturalAnswer(userQuery, finalAnswer));
        Debug.Log("🔥 FINAL ANSWER FROM LLM ROUTING 🔥");
        Debug.Log("FINAL ANSWER: " + finalAnswer);

        // if (responseText != null)
        //     responseText.text = finalAnswer;
    }

    // ---------- JSON Mapping Classes ----------

    [System.Serializable]
    public class LLMMessage
    {
        public string role;
        public string content;
    }

    [System.Serializable]
    public class LLMChoice
    {
        public LLMMessage message;
    }

    [System.Serializable]
    public class LLMResponse
    {
        public LLMChoice[] choices;
    }

    [System.Serializable]
    public class IntentData
    {
        public string intent;
        public float[] box;
    }
}