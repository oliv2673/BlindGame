
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectPlacement : MonoBehaviour
{
    [Header("Train Prefabs")]
    public GameObject goodTrainPrefab;
    public GameObject[] badTrainPrefabs;

    [Header("Spawn Settings")]
    public int maxSections = 10;

    [Range(0, 100)]
    public int badTrainChance = 80;

    [Header("Sounds")]
    public AudioSource audioSource;
    public AudioClip correctSound;
    public AudioClip wrongSound;

    public int TotalSpawned => totalSpawned;
    public int MaxSections => maxSections;
    public bool CanAnswerCurrentWagon => !tutorialSessionActive || tutorialCanAnswer;

    private GameObject lastSpawnedTrain;
    private GameObject lastSpawnedTrainInstance;
    private bool currentTrainIsBad;

    private int totalSpawned = 0;
    private int correctStreak = 0;

    private int spawnIndex = 0;
    private float trainLength;

    private bool hasAnsweredCurrentTrain = false;

    private List<GameObject> spawnedTrains = new List<GameObject>();

    [Header("Tutorial")]
    public bool tutorial = false;
    public TMP_Text tutorialText;
    [Min(1f)] public float tutorialPageDuration = 4f;
    public GameObject tutorialBadTrainPrefab;
    public AudioClip dogAnomalySound;

    private static bool tutorialPlayedThisSession;
    private bool tutorialSessionActive;
    private bool tutorialCanAnswer;
    private int tutorialWagonNumber;
    private GameObject tutorialDisplay;

    void Start()
    {
        trainLength = GetLength(goodTrainPrefab);

        // First train stays permanently.
        totalSpawned = 1;
        spawnIndex = 0;
        currentTrainIsBad = false;
        hasAnsweredCurrentTrain = false;

        if (tutorial)
            TryStartTutorial();
    }

    public void SubmitAnswer(bool choseAnomaly)
    {
        if (hasAnsweredCurrentTrain || !CanAnswerCurrentWagon)
            return;

        hasAnsweredCurrentTrain = true;
        bool correct = choseAnomaly == currentTrainIsBad;
        if (tutorialSessionActive)
            HandleTutorialAnswer(correct);

        if (correct)
        {
            Debug.Log("Correct answer!");
            correctStreak++;

            if (audioSource != null && correctSound != null)
                audioSource.PlayOneShot(correctSound);

            SpawnTrain(false);
        }
        else
        {
            Debug.Log("Wrong answer!");
            correctStreak = 0;
            StopCurrentWagonSound();

            if (audioSource != null && wrongSound != null)
                audioSource.PlayOneShot(wrongSound);

            totalSpawned = 0;
            SpawnTrain(true);
        }
    }

    void SpawnTrain(bool forceGood)
    {
        Debug.Log("Spawning train. Total spawned: " + totalSpawned + " / " + maxSections);
        if (totalSpawned >= maxSections)
        {
            Debug.Log("Maximum number of trains reached!");
            return;
        }

        GameObject selectedTrain;
        if (tutorialSessionActive && tutorialWagonNumber == 2)
        {
            selectedTrain = tutorialBadTrainPrefab;
            if (selectedTrain == null)
            {
                Debug.LogError("Tutorial bad train prefab is not assigned.", this);
                return;
            }
        }
        else if (forceGood || (tutorialSessionActive && tutorialWagonNumber == 1))
        {
            selectedTrain = goodTrainPrefab;
        }
        else
        {
            selectedTrain = ChooseRandomTrain();
        }

        if (selectedTrain == null)
            return;

        Vector3 trainPosition = transform.position +
            transform.right * (trainLength * (spawnIndex + 1));

        GameObject spawnedTrain = Instantiate(
            selectedTrain,
            trainPosition,
            transform.rotation
        );

        if (selectedTrain == tutorialBadTrainPrefab)
        {
            PlayDogAnomalySound(spawnedTrain);
            if (tutorialSessionActive && tutorialWagonNumber == 2)
                tutorialCanAnswer = true;
        }

        // Debug.Log("Train spawned: " + selectedTrain.name);

        spawnedTrains.Add(spawnedTrain);

        lastSpawnedTrain = selectedTrain;
        lastSpawnedTrainInstance = spawnedTrain;
        currentTrainIsBad = selectedTrain != goodTrainPrefab;

        totalSpawned++;
        spawnIndex++;
        hasAnsweredCurrentTrain = false;

        // Keep only the two newest spawned trains.
        while (spawnedTrains.Count > 2)
        {
            GameObject oldestTrain = spawnedTrains[0];

            if (oldestTrain != null)
                Destroy(oldestTrain);

            spawnedTrains.RemoveAt(0);
        }

        Debug.Log("Spawned train " + totalSpawned + " / " + maxSections);
    }

    GameObject ChooseRandomTrain()
    {
        List<GameObject> availableBadTrains = new List<GameObject>();

        foreach (GameObject train in badTrainPrefabs)
        {
            if (train != null && train != lastSpawnedTrain)
                availableBadTrains.Add(train);
        }

        bool goodAvailable =
            goodTrainPrefab != null &&
            goodTrainPrefab != lastSpawnedTrain;

        bool wantBad = Random.Range(0, 100) < badTrainChance;

        if (wantBad && availableBadTrains.Count > 0)
            return availableBadTrains[Random.Range(0, availableBadTrains.Count)];

        if (!wantBad && goodAvailable)
            return goodTrainPrefab;

        if (availableBadTrains.Count > 0)
            return availableBadTrains[Random.Range(0, availableBadTrains.Count)];

        if (goodTrainPrefab != null)
            return goodTrainPrefab;

        return null;
    }

    float GetLength(GameObject prefab)
    {
        Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError(prefab.name + " has no Renderer!");
            return 0f;
        }

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        return bounds.size.x;
    }

    private void TryStartTutorial()
    {
        if (!tutorial || tutorialPlayedThisSession)
            return;

        if (tutorialBadTrainPrefab == null)
        {
            Debug.LogError("Tutorial bad train prefab is not assigned.", this);
            return;
        }

        if (dogAnomalySound == null)
        {
            Debug.LogError("Dog anomaly sound is not assigned.", this);
            return;
        }

        if (tutorialText == null)
            tutorialText = CreateTutorialText();

        if (tutorialText == null)
            return;

        if (tutorialDisplay == null)
            tutorialDisplay = tutorialText.gameObject;

        tutorialDisplay.SetActive(true);
        tutorialPlayedThisSession = true;
        tutorialSessionActive = true;
        tutorialCanAnswer = false;
        tutorialWagonNumber = 1;
        StartCoroutine(PlayTutorialPages());
    }

    private IEnumerator PlayTutorialPages()
    {
        string[] pages =
        {
            "Welcome to The Last Exit.",
            "WASD to move\nMouse to look\nLeft click to interact",
            "Travel through the train and compare each wagon with the standard wagon. Decide whether it is normal or has an anomaly.",
            "This first wagon is always a good wagon. Use it as your standard for comparison."
        };

        foreach (string page in pages)
        {
            ShowTutorialText(page);
            yield return new WaitForSeconds(tutorialPageDuration);
        }

        HideTutorialText();
        tutorialCanAnswer = true;
    }

    private TMP_Text CreateTutorialText()
    {
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            Debug.LogError("Cannot display the tutorial because no default TextMeshPro font is configured.", this);
            return null;
        }

        GameObject canvasObject = new GameObject(
            "Tutorial Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler canvasScaler = canvasObject.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject panelObject = new GameObject("Tutorial Panel", typeof(RectTransform), typeof(Image));
        tutorialDisplay = panelObject;
        panelObject.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.1f, 0.66f);
        panelRect.anchorMax = new Vector2(0.9f, 0.92f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.8f);
        panelImage.raycastTarget = false;

        GameObject textObject = new GameObject(
            "Tutorial Text",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );
        textObject.transform.SetParent(panelObject.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 16f);
        textRect.offsetMax = new Vector2(-24f, -16f);

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.font = defaultFont;
        text.fontSize = 32f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void ShowTutorialText(string text)
    {
        if (tutorialDisplay != null)
            tutorialDisplay.SetActive(true);

        tutorialText.text = text;
    }

    private void HideTutorialText()
    {
        tutorialText.text = string.Empty;
        if (tutorialDisplay != tutorialText.gameObject)
            tutorialDisplay.SetActive(false);
    }

    private void HandleTutorialAnswer(bool wasCorrect)
    {
        if (!wasCorrect)
        {
            string retryMessage = tutorialWagonNumber == 2
                ? "Listen carefully in wagon one again, so you can spot the mistake in wagon two."
                : "The first train is always good.";

            tutorialWagonNumber = 1;
            tutorialCanAnswer = false;
            StartCoroutine(ShowTutorialMessage(retryMessage));
            return;
        }

        if (tutorialWagonNumber == 1)
        {
            tutorialWagonNumber = 2;
            tutorialCanAnswer = false;
        }
        else if (tutorialWagonNumber == 2)
        {
            CompleteTutorial();
        }
    }

    private IEnumerator ShowTutorialMessage(string message)
    {
        ShowTutorialText(message);
        yield return new WaitForSeconds(tutorialPageDuration);

        if (tutorialSessionActive)
        {
            HideTutorialText();
            tutorialCanAnswer = true;
        }
    }

    private void PlayDogAnomalySound(GameObject wagon)
    {
        if (dogAnomalySound == null)
        {
            Debug.LogError("Dog anomaly sound is not assigned.", this);
            return;
        }

        AudioSource wagonAudio = wagon.GetComponent<AudioSource>();
        if (wagonAudio == null)
            wagonAudio = wagon.AddComponent<AudioSource>();

        wagonAudio.playOnAwake = false;
        wagonAudio.loop = false;
        wagonAudio.spatialBlend = 1f;
        wagonAudio.minDistance = 1f;
        wagonAudio.maxDistance = Mathf.Max(trainLength * 2f, 20f);
        wagonAudio.PlayOneShot(dogAnomalySound);
    }

    private void StopCurrentWagonSound()
    {
        if (lastSpawnedTrainInstance == null)
            return;

        AudioSource wagonAudio = lastSpawnedTrainInstance.GetComponent<AudioSource>();
        if (wagonAudio != null)
            wagonAudio.Stop();
    }

    private void CompleteTutorial()
    {
        HideTutorialText();
        tutorialSessionActive = false;
        tutorialCanAnswer = true;
        tutorialWagonNumber = 0;
    }

}
