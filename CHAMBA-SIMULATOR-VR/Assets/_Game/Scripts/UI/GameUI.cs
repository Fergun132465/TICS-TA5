using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class GameUI : MonoBehaviour
{
    [Header("Existing scene UI")]
    [SerializeField] private GameObject cvPanel;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text interactionText;

    private TMP_InputField playerNameInput;
    private TMP_Text validationText;
    private TMP_Text deliveryText;
    private TMP_Text dialogueText;
    private GameObject dialoguePanel;
    private GameObject achievementPanel;
    private GameObject mixPanel;
    private Image mixFill;
    private TMP_Text mixPercent;
    private GameObject pausePanel;
    private PlayerMovement movement;
    private PlayerLook look;
    private PlayerInteraction interaction;
    private WorkManager manager;
    private Coroutine messageRoutine;

    private static readonly Color Charcoal = new Color(0.10f, 0.12f, 0.13f, 0.96f);
    private static readonly Color SafetyYellow = new Color(1f, 0.73f, 0.08f, 1f);
    private static readonly Color Paper = new Color(0.96f, 0.94f, 0.88f, 1f);

    private void Awake()
    {
        manager = WorkManager.Instance;
        if (cvPanel == null)
        {
            Transform panel = transform.Find("CVPanel");
            if (panel != null) cvPanel = panel.gameObject;
        }
        objectiveText ??= FindText("ObjectiveText");
        interactionText ??= FindText("InteractionText");
        movement = FindAnyObjectByType<PlayerMovement>();
        look = FindAnyObjectByType<PlayerLook>();
        interaction = FindAnyObjectByType<PlayerInteraction>();
        BuildRuntimeWidgets();
        if (cvPanel != null) cvPanel.SetActive(false);
        if (manager != null) manager.StateChanged += RefreshHud;
        RefreshHud();
    }

    private void Start()
    {
        if (manager == null) manager = WorkManager.Instance;
        if (manager != null)
        {
            manager.StateChanged -= RefreshHud;
            manager.StateChanged += RefreshHud;
        }
        RefreshHud();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.StateChanged -= RefreshHud;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }

    public void ConfigureReferences(GameObject panel, TMP_Text objective, TMP_Text prompt)
    {
        cvPanel = panel;
        objectiveText = objective;
        interactionText = prompt;
    }

    private void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current == null || !UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (cvPanel != null && cvPanel.activeSelf) return;
        if (pausePanel != null && pausePanel.activeSelf) ResumeGame();
        else OpenPause();
    }

    public void OpenCV()
    {
        if (manager == null || manager.IsHired || cvPanel == null) return;
        cvPanel.SetActive(true);
        SetModal(true);
        if (playerNameInput != null)
        {
            playerNameInput.text = string.Empty;
            EventSystem.current?.SetSelectedGameObject(playerNameInput.gameObject);
            playerNameInput.Select();
            playerNameInput.ActivateInputField();
        }
        if (validationText != null) validationText.text = string.Empty;
    }

    private void SubmitCV()
    {
        if (manager == null || playerNameInput == null) return;
        string candidate = playerNameInput.text == null ? string.Empty : playerNameInput.text.Trim();
        if (string.IsNullOrWhiteSpace(candidate))
        {
            if (validationText != null) validationText.text = "Escribe tu nombre para entregar el CV.";
            return;
        }
        if (!manager.TryHire(candidate)) return;
        cvPanel.SetActive(false);
        SetModal(false);
        ShowDialogue($"¡Estás contratado, {manager.PlayerName}! Agarra tu pala y ponte a chambear.");
        RefreshHud();
    }

    public void ShowDialogue(string message)
    {
        if (dialoguePanel == null) return;
        dialogueText.text = message;
        dialoguePanel.SetActive(true);
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(HideAfter(dialoguePanel, 4.5f));
    }

    public void ShowAchievement(string title, string description)
    {
        if (achievementPanel == null) return;
        achievementPanel.SetActive(true);
        TMP_Text[] texts = achievementPanel.GetComponentsInChildren<TMP_Text>(true);
        if (texts.Length > 0) texts[0].text = title;
        if (texts.Length > 1) texts[1].text = description;
        StartCoroutine(HideAfter(achievementPanel, 4f));
    }

    public void SetMixProgress(float value, bool visible)
    {
        if (mixPanel == null) return;
        mixPanel.SetActive(visible);
        if (mixFill != null) mixFill.fillAmount = Mathf.Clamp01(value);
        if (mixPercent != null) mixPercent.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
    }

    public void SetInteractionPrompt(string prompt)
    {
        if (interactionText == null) return;
        interactionText.text = prompt;
        interactionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(prompt));
    }

    private void RefreshHud()
    {
        if (manager == null) manager = WorkManager.Instance;
        if (manager == null) return;
        if (objectiveText != null)
        {
            objectiveText.text = manager.State switch
            {
                WorkState.AwaitingCV => "OBJETIVO  ·  Habla con el ingeniero",
                WorkState.CollectShovel => "OBJETIVO  ·  Agarra la pala",
                WorkState.MixConcrete => "OBJETIVO  ·  Prepara la mezcla de concreto",
                WorkState.CollectBucket => "OBJETIVO  ·  Recoge el balde vacío",
                WorkState.FillBucket => "OBJETIVO  ·  Llena el balde de concreto",
                WorkState.DeliverConcrete => "OBJETIVO  ·  Entrega el concreto al ingeniero",
                _ => string.Empty
            };
        }
        if (deliveryText != null) deliveryText.text = $"ENTREGAS  {manager.Deliveries}";
    }

    private void OpenPause()
    {
        if (pausePanel == null) return;
        pausePanel.SetActive(true);
        SetModal(true);
        Time.timeScale = 0f;
    }

    private void ResumeGame()
    {
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        SetModal(false);
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetModal(bool open)
    {
        VRPlayerGate vrPlayer = FindAnyObjectByType<VRPlayerGate>();
        if (vrPlayer != null)
        {
            vrPlayer.SetMovementEnabled(!open);
            vrPlayer.SetInteractionEnabled(!open);
            if (interaction != null) interaction.SetInteractionEnabled(!open);
            return;
        }

        if (movement != null) movement.SetMovementEnabled(!open);
        if (look != null) look.SetLookEnabled(!open);
        if (interaction != null) interaction.SetInteractionEnabled(!open);
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    private IEnumerator HideAfter(GameObject target, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (target != null) target.SetActive(false);
    }

    private void BuildRuntimeWidgets()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        TMP_FontAsset font = objectiveText != null ? objectiveText.font : TMP_Settings.defaultFontAsset;
        if (font == null) font = TMP_Settings.defaultFontAsset;

        if (cvPanel != null)
        {
            TMP_Text nameLabel = CreateText("PlayerNameLabel", cvPanel.transform, font, 23, new Color(0.12f, 0.13f, 0.14f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(680f, 38f), TextAlignmentOptions.Center);
            nameLabel.text = "Nombre del postulante";
            RectTransform titleRect = cvPanel.transform.Find("CVTitle") as RectTransform;
            if (titleRect != null) PositionBelow(nameLabel.rectTransform, titleRect, 18f);

            playerNameInput = CreateInput(cvPanel.transform, font);
            PositionBelow(playerNameInput.GetComponent<RectTransform>(), nameLabel.rectTransform, 12f);
            validationText = CreateText("CVValidation", cvPanel.transform, font, 18, new Color(0.95f, 0.28f, 0.2f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 75f), new Vector2(760f, 34f), TextAlignmentOptions.Center);
            CreateButton("Entregar CV", cvPanel.transform, font, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(300f, 58f), SubmitCV);
        }

        deliveryText = CreateText("DeliveryCounter", canvas.transform, font, 26, Paper, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(320f, 50f), TextAlignmentOptions.Right);
        deliveryText.rectTransform.pivot = Vector2.one;
        dialoguePanel = CreatePanel("DialoguePanel", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(900f, 88f), Charcoal);
        dialogueText = CreateText("DialogueText", dialoguePanel.transform, font, 25, Paper, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        dialogueText.margin = new Vector4(24, 10, 24, 10);
        dialoguePanel.SetActive(false);

        mixPanel = CreatePanel("MixProgressPanel", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -145f), new Vector2(480f, 82f), Charcoal);
        CreateText("MixLabel", mixPanel.transform, font, 22, Paper, new Vector2(0f, 0.52f), new Vector2(1f, 1f), new Vector2(12f, -4f), new Vector2(-24f, 0f), TextAlignmentOptions.Center).text = "Preparando concreto...";
        mixPercent = CreateText("MixPercent", mixPanel.transform, font, 16, SafetyYellow, new Vector2(1f, 0.52f), new Vector2(1f, 1f), new Vector2(-38f, -4f), new Vector2(64f, 28f), TextAlignmentOptions.Right);
        GameObject bar = CreatePanel("MixBar", mixPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0.42f), new Vector2(0f, 8f), new Vector2(-30f, -12f), new Color(0.32f, 0.34f, 0.35f, 1f));
        GameObject fill = CreatePanel("MixFill", bar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, SafetyYellow);
        mixFill = fill.GetComponent<Image>();
        mixFill.type = Image.Type.Filled;
        mixFill.fillMethod = Image.FillMethod.Horizontal;
        mixFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        mixFill.fillAmount = 0f;
        mixPanel.SetActive(false);

        achievementPanel = CreatePanel("AchievementPanel", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(680f, 118f), Charcoal);
        TMP_Text achievementTitle = CreateText("AchievementTitle", achievementPanel.transform, font, 25, SafetyYellow, new Vector2(0f, 0.52f), new Vector2(1f, 1f), new Vector2(20f, -6f), new Vector2(-40f, 0f), TextAlignmentOptions.Center);
        achievementTitle.text = "¡Felicidades, obtuviste la pala!";
        TMP_Text achievementBody = CreateText("AchievementDescription", achievementPanel.transform, font, 20, Paper, new Vector2(0f, 0f), new Vector2(1f, 0.52f), new Vector2(20f, 4f), new Vector2(-40f, 0f), TextAlignmentOptions.Center);
        achievementBody.text = "Oficialmente eres un chambeador.";
        achievementPanel.SetActive(false);

        pausePanel = CreatePanel("PausePanel", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 440f), Charcoal);
        CreateText("PauseTitle", pausePanel.transform, font, 34, SafetyYellow, new Vector2(0f, 0.73f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center).text = "PAUSA";
        CreateButton("Continuar", pausePanel.transform, font, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(330f, 60f), ResumeGame);
        CreateButton("Reiniciar partida", pausePanel.transform, font, new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(330f, 60f), RestartGame);
        CreateButton("Salir del juego", pausePanel.transform, font, new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(330f, 60f), Application.Quit);
        pausePanel.SetActive(false);
    }

    private TMP_InputField CreateInput(Transform parent, TMP_FontAsset font)
    {
        GameObject root = CreatePanel("PlayerNameInput", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(680f, 54f), Paper);
        root.GetComponent<Image>().raycastTarget = true;
        TMP_InputField input = root.AddComponent<TMP_InputField>();
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 32;
        GameObject textObject = new GameObject("InputText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(root.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        Stretch(textRect, new Vector2(18f, 6f), new Vector2(-18f, -6f));
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.font = font; text.fontSize = 24; text.color = new Color(0.12f, 0.13f, 0.14f); text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
        GameObject placeholderObject = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        placeholderObject.transform.SetParent(root.transform, false);
        RectTransform placeholderRect = placeholderObject.GetComponent<RectTransform>();
        Stretch(placeholderRect, new Vector2(18f, 6f), new Vector2(-18f, -6f));
        TMP_Text placeholder = placeholderObject.GetComponent<TMP_Text>();
        placeholder.font = font; placeholder.fontSize = 22; placeholder.fontStyle = FontStyles.Italic; placeholder.color = new Color(0.38f, 0.4f, 0.4f); placeholder.text = "Escribe tu nombre"; placeholder.raycastTarget = false;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.targetGraphic = root.GetComponent<Image>();
        return input;
    }

    private void PositionBelow(RectTransform element, RectTransform preceding, float gap)
    {
        RectTransform panelRect = cvPanel.GetComponent<RectTransform>();
        if (panelRect == null) return;

        Vector3[] corners = new Vector3[4];
        preceding.GetWorldCorners(corners);
        float precedingBottom = panelRect.InverseTransformPoint(corners[0]).y;
        float elementCenterY = precedingBottom - gap - element.rect.height * 0.5f;
        float panelTop = panelRect.rect.yMax;

        element.anchorMin = new Vector2(0.5f, 1f);
        element.anchorMax = new Vector2(0.5f, 1f);
        element.pivot = new Vector2(0.5f, 0.5f);
        element.anchoredPosition = new Vector2(0f, elementCenterY - panelTop);
    }

    private void CreateButton(string label, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 offset, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreatePanel(label.Replace(' ', '_'), parent, anchor, anchor, offset, size, SafetyYellow);
        go.GetComponent<Image>().raycastTarget = true;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.84f, 0.28f);
        colors.pressedColor = new Color(0.86f, 0.55f, 0.04f);
        button.colors = colors;
        button.onClick.AddListener(action);
        TMP_Text labelText = CreateText("Label", go.transform, font, 23, new Color(0.12f, 0.13f, 0.14f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        labelText.text = label;
    }

    private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offset, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = offset; rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
    }

    private TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offset, Vector2 sizeDelta, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = offset; rect.sizeDelta = sizeDelta;
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = font; text.fontSize = size; text.color = color; text.alignment = alignment; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = min; rect.offsetMax = max;
    }

    private TMP_Text FindText(string objectName)
    {
        Transform child = transform.Find(objectName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}
