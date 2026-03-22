using UnityEngine;
using System.Collections;
using System.Text;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;

public class LLMClient : MonoBehaviour
{
    [Header("OpenRouter Settings")]
    public string apiKey = "";
    private string endpoint = "https://openrouter.ai/api/v1/chat/completions";

    [Header("UI References")]
    public TMP_InputField inputField;
    public TMP_Text responseText;

    [Header("Chat UI")]
    public Transform chatContent;
    public TMP_Text messageTemplate;

    void Start()
    {
        if (messageTemplate != null && messageTemplate.gameObject.activeSelf)
        {
            // Keep template hidden; instantiated copies are used for actual messages.
            messageTemplate.gameObject.SetActive(false);
        }
    }

    public void SendUserQuery()
    {
        Debug.Log("BUTTON CLICKED");

        if (inputField == null)
        {
            Debug.LogError("InputField not assigned.");
            return;
        }

        if (chatContent == null)
        {
            Debug.LogError("ChatContent not assigned.");
            return;
        }

        if (messageTemplate == null)
        {
            Debug.LogError("MessageTemplate not assigned.");
            return;
        }

        string userQuery = inputField.text;

        if (string.IsNullOrEmpty(userQuery))
        {
            Debug.Log("Empty query.");
            return;
        }

        Debug.Log("LLM PIPELINE STARTED");

        AddMessage("You: " + userQuery);

        if (responseText != null)
            responseText.text = "Thinking (LLM)...";

        inputField.text = "";

        StartCoroutine(SendRequest(userQuery));
    }

    void AddMessage(string msg)
    {
        if (chatContent == null || messageTemplate == null)
            return;

        TMP_Text newMsg = Instantiate(messageTemplate, chatContent, false);
        newMsg.gameObject.SetActive(true);
        newMsg.enableWordWrapping = true;
        newMsg.overflowMode = TextOverflowModes.Overflow;
        newMsg.text = msg;

        newMsg.ForceMeshUpdate();

        RectTransform contentRect = chatContent as RectTransform;
        RectTransform msgRect = newMsg.rectTransform;

        if (contentRect != null && msgRect != null)
        {
            float targetWidth = Mathf.Max(100f, contentRect.rect.width - 20f);
            Vector2 preferred = newMsg.GetPreferredValues(msg, targetWidth, 0f);
            float targetHeight = Mathf.Max(preferred.y + 12f, msgRect.rect.height);

            msgRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);

            LayoutElement le = newMsg.GetComponent<LayoutElement>();
            if (le == null)
                le = newMsg.gameObject.AddComponent<LayoutElement>();

            le.preferredHeight = targetHeight;
            le.flexibleHeight = 0f;
        }

        StartCoroutine(ScrollAfterLayout());
    }

    IEnumerator ScrollAfterLayout()
    {
        yield return null;

        if (chatContent is RectTransform contentRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        AutoScroll autoScroll = chatContent.GetComponentInParent<AutoScroll>();
        if (autoScroll != null)
            autoScroll.ScrollToBottom();
    }

    IEnumerator GenerateNaturalAnswer(string question, string computedResult)
    {
        string safeQuestion = question.Replace("\"", "\\\"");
        string safeComputedResult = computedResult.Replace("\"", "\\\"");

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
                    ""content"": ""User asked: " + safeQuestion + @" . Computed result: " + safeComputedResult + @" . Respond naturally in one short sentence.""
                }
            ]
        }";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        UnityWebRequest request = new UnityWebRequest(endpoint, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);
        request.SetRequestHeader("Accept", "application/json");
        request.SetRequestHeader("HTTP-Referer", "http://localhost");
        request.SetRequestHeader("X-Title", "UnityGeometryProject");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string raw = request.downloadHandler.text;

            LLMResponse parsed = JsonUtility.FromJson<LLMResponse>(raw);

            if (parsed != null && parsed.choices != null && parsed.choices.Length > 0)
            {
                string naturalAnswer = parsed.choices[0].message.content.Trim();

                if (responseText != null)
                    responseText.text = naturalAnswer;

                AddMessage("Assistant: " + naturalAnswer);
            }
            else
            {
                if (responseText != null)
                    responseText.text = computedResult;

                AddMessage("Assistant: " + computedResult);
            }
        }
        else
        {
            Debug.LogError(request.error);

            if (responseText != null)
                responseText.text = computedResult;

            AddMessage("Assistant: " + computedResult);
        }
    }

    IEnumerator SendRequest(string userQuery)
    {
        string safeUserQuery = userQuery.Replace("\"", "\\\"");

        string jsonBody =
        @"{
            ""model"": ""arcee-ai/trinity-large-preview:free"",
            ""messages"": [
                {
                    ""role"": ""system"",
                    ""content"": ""You are a geometry and scene intent extractor. Return ONLY valid minified JSON. Supported intents: volume, surface_area, dimensions, fit, fit_selected, list_objects, get_properties, get_complete_info, wrap_in_box. Use fit only for box dimensions and return {\""intent\"":\""fit\"",\""box\"":[x,y,z]}. Use fit_selected when user asks if one selected object fits in another selected object: {\""intent\"":\""fit_selected\""}. Use wrap_in_box when user asks to wrap/pack/enclose the selected object in a generated box: {\""intent\"":\""wrap_in_box\""}. For list_objects: {\""intent\"":\""list_objects\""}. For get_properties: {\""intent\"":\""get_properties\""}. For get_complete_info: {\""intent\"":\""get_complete_info\""}.""
                },
                {
                    ""role"": ""user"",
                    ""content"": """ + safeUserQuery + @"""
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
            Debug.LogError("LLM Error: " + request.error);

            if (responseText != null)
                responseText.text = "LLM Error.";

            AddMessage("Assistant: LLM Error.");
            yield break;
        }

        Debug.Log("LLM RESPONSE RECEIVED");

        string raw = request.downloadHandler.text;

        LLMResponse parsed = JsonUtility.FromJson<LLMResponse>(raw);

        if (parsed == null || parsed.choices == null || parsed.choices.Length == 0)
        {
            Debug.LogError("Failed to parse LLM response.");

            if (responseText != null)
                responseText.text = "LLM Parse Error.";

            AddMessage("Assistant: LLM Parse Error.");
            yield break;
        }

        string content = parsed.choices[0].message.content.Trim();

        Debug.Log("LLM JSON CONTENT:");
        Debug.Log(content);

        IntentData intentData = JsonUtility.FromJson<IntentData>(content);

        if (intentData == null)
        {
            Debug.LogError("Intent parsing failed.");

            if (responseText != null)
                responseText.text = "Intent Parse Error.";

            AddMessage("Assistant: Intent Parse Error.");
            yield break;
        }

        // Handle intents that don't require a selected object
        if (intentData.intent == "list_objects")
        {
            SceneObjectLister sceneObjects = FindObjectOfType<SceneObjectLister>();
            if (sceneObjects == null)
            {
                GameObject go = new GameObject("SceneObjectLister");
                sceneObjects = go.AddComponent<SceneObjectLister>();
            }

            string objectsList = sceneObjects.ListAllObjectsInScene();
            StartCoroutine(GenerateNaturalAnswer(userQuery, objectsList));
            yield break;
        }

        if (intentData.intent == "fit_selected")
        {
            ObjectSelector selector = FindObjectOfType<ObjectSelector>();
            if (selector == null)
            {
                if (responseText != null)
                    responseText.text = "ObjectSelector not found in scene.";

                AddMessage("Assistant: ObjectSelector not found in scene.");
                yield break;
            }

            string fitSummary;
            selector.TryFitSelectedObjectsAndVisualize(out fitSummary);

            Debug.Log("FINAL ANSWER: " + fitSummary);
            StartCoroutine(GenerateNaturalAnswer(userQuery, fitSummary));
            yield break;
        }

        // Other intents require a selected object
        if (ObjectSelector.selectedObject == null)
        {
            if (responseText != null)
                responseText.text = "Please select an object first.";

            AddMessage("Assistant: Please select an object first.");
            yield break;
        }

        GeometryAnalyzer ga = ObjectSelector.selectedObject;

        string finalAnswer = "";
        bool useNaturalizer = true;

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

                    if (fitResult == "obj_in_box")
                        finalAnswer = "Yes, the object fits inside a " + boxDesc + " box.";
                    else if (fitResult == "box_in_obj")
                        finalAnswer = "No, the object does not fit in the " + boxDesc + " box.";
                    else
                        finalAnswer = "Neither fits inside the other.";
                }
                else
                {
                    finalAnswer = "Invalid box dimensions.";
                }

                break;

            case "get_properties":
                finalAnswer = ga.GetMaterialInfo() + "\n" + ga.GetPhysicalProperties();
                break;

            case "get_complete_info":
                finalAnswer = ga.GetCompleteObjectInfo();
                break;

            case "wrap_in_box":
                finalAnswer = ga.WrapObjectInTransparentBox();
                useNaturalizer = false;
                break;

            default:
                finalAnswer = "Unknown intent.";
                break;
        }

        Debug.Log("FINAL ANSWER: " + finalAnswer);

        if (useNaturalizer)
        {
            StartCoroutine(GenerateNaturalAnswer(userQuery, finalAnswer));
        }
        else
        {
            if (responseText != null)
                responseText.text = finalAnswer;

            AddMessage("Assistant: " + finalAnswer);
        }
    }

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
