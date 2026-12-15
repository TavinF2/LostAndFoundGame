using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class OllamaManager : MonoBehaviour
{
    [Header("Ollama Settings")]
    [SerializeField]
    private string apiURL =
        "http://localhost:11434/api/embed";

    [SerializeField]
    private string model =
        "nomic-embed-text";

    [Serializable]
    private class EmbeddingRequest
    {
        public string model;
        public string[] input;
    }

    [Serializable]
    private class EmbeddingResponse
    {
        public float[][] embeddings;
    }

    public IEnumerator GetEmbeddings(
        string[] texts,
        Action<float[][]> callback)
    {
        EmbeddingRequest data = new EmbeddingRequest
        {
            model = model,
            input = texts
        };

        string json = JsonConvert.SerializeObject(data);

        using UnityWebRequest request =
            UnityWebRequest.Post(
                apiURL, json, "application/json");

        request.timeout = 60;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                "Ollama Error: " + request.error +
                "\n" + request.downloadHandler.text);

            callback?.Invoke(null);
            yield break;
        }

        EmbeddingResponse response =
            JsonConvert.DeserializeObject<EmbeddingResponse>(
                request.downloadHandler.text);

        callback?.Invoke(response?.embeddings);
    }

    public static float CosineSimilarity(float[] a, float[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
            return 0f;

        float dot = 0f;
        float magnitudeA = 0f;
        float magnitudeB = 0f;

        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];

            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        float denominator =
            Mathf.Sqrt(magnitudeA * magnitudeB);

        if (denominator == 0f)
            return 0f;

        return dot / denominator;
    }
}