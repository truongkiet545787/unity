using System;
using System.Collections.Generic;
using PoseKart.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PoseKart.UI
{
    [DisallowMultipleComponent]
    public sealed class PoseKartGraphicsSettingsUI : MonoBehaviour
    {
        private const string SettingsRootName = "PoseKart_Settings";
        private const string MasterKey = "PoseKart_Settings_MasterVolume";
        private const string MusicKey = "PoseKart_Settings_MusicVolume";
        private const string SfxKey = "PoseKart_Settings_SfxVolume";
        private const string MotionBlurKey = "PoseKart_Settings_MotionBlur";
        private const string PostKey = "PoseKart_Settings_PostProcessing";
        private const string BloomKey = "PoseKart_Settings_Bloom";
        private const string ShadowKey = "PoseKart_Settings_ShadowQuality";
        private const string ShadowKeyV2 = "PoseKart_Settings_ShadowQuality_V2";
        private const string LanguageKey = "PoseKart_Settings_Language";

        [Header("Graphics Buttons")]
        [SerializeField] private Button motionBlurButton;
        [SerializeField] private Button postButton;
        [SerializeField] private Button bloomButton;
        [SerializeField] private Button shadowQualityButton;

        [Header("Audio Controls")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;

        [Header("Language Control")]
        [SerializeField] private Dropdown languageDropdown;

        [Header("Graphics Defaults")]
        [SerializeField] private bool motionBlurEnabled = true;
        [SerializeField] private bool postEnabled = true;
        [SerializeField] private bool bloomEnabled = true;
        // 0 = Off, 1 = Low, 2 = Medium, 3 = High.
        [SerializeField, Range(0, 3)] private int shadowQualityLevel = 2;

        private Canvas canvas;
        private Transform root;
        private GameObject openObject;
        private GameObject pageObject;
        private GameObject scrollbarObject;
        private GameObject headerObject;
        private GameObject descriptionObject;
        private GameObject[] panelObjects;

        private Button openButton;
        private Button closeButton;
 
        private ScrollRect scrollRect;

        private Sprite uiSprite;
        private Font uiFont;
        private bool initialized;
        private bool listenersBound;
        private bool applying;

        public static void AttachToCanvas(Canvas targetCanvas)
        {
            if (targetCanvas == null)
                return;

            PoseKartGraphicsSettingsUI ui =
                targetCanvas.GetComponent<PoseKartGraphicsSettingsUI>();

            if (ui == null)
                ui = targetCanvas.gameObject.AddComponent<PoseKartGraphicsSettingsUI>();

            ui.Initialize(targetCanvas);
        }

        private void Awake()
        {
            Initialize(GetComponent<Canvas>());
        }

        private void Start()
        {
            Initialize(canvas != null ? canvas : GetComponent<Canvas>());
        }

        private void Initialize(Canvas targetCanvas)
        {
            if (targetCanvas != null)
                canvas = targetCanvas;

            if (canvas == null || initialized)
                return;

            root = FindDeep(canvas.transform, SettingsRootName);
            if (root == null)
            {
                Debug.LogWarning(
                    "[PoseKart Settings] PoseKart_Settings was not found.", this);
                initialized = true;
                return;
            }

            uiFont = FindExistingText(root)?.font
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiSprite = FindExistingSprite(root);

            ResolveReferences();
            ConfigureScroll();

            EnsureControls();
            CachePanelObjects();
            BindButtons();
            LoadSettings();
            ShowSettings(false);

            initialized = true;
        }

        private void ResolveReferences()
        {
            openObject = FindDeep(root, "GRAPHICSButton")?.gameObject;
            openButton = openObject != null
                ? openObject.GetComponent<Button>()
                : null;

            Transform close = FindDeep(root, "CLOSEButton");
            closeButton = close != null ? close.GetComponent<Button>() : null;

            Transform scroll = FindDeep(root, "Scroll View");
            pageObject = scroll != null ? scroll.gameObject : null;
            scrollRect = pageObject != null
                ? pageObject.GetComponent<ScrollRect>()
                : null;

            Scrollbar scrollbar = root.GetComponentInChildren<Scrollbar>(true);
            scrollbarObject = scrollbar != null ? scrollbar.gameObject : null;

            headerObject =
                FindDeep(root, "Header: SETTINGS + Close")?.gameObject;
            descriptionObject =
                FindDeep(root, "Adjust visual effects for performance and comfort.Label")
                ?.gameObject;
         

            if (motionBlurButton == null)
                motionBlurButton = FindButton("MotionBlurButton");
            if (postButton == null)
                postButton = FindButton("PostProcessingButton");
            if (bloomButton == null)
                bloomButton = FindButton("BloomButton");
            if (shadowQualityButton == null)
                shadowQualityButton = FindButton("ShadowQualityButton");
        }

        private Button FindButton(string objectName)
        {
            Transform found = FindDeep(root, objectName);
            return found != null ? found.GetComponent<Button>() : null;
        }

        private void ConfigureScroll()
        {
            if (scrollRect == null)
                return;

            Transform viewport = FindDeep(scrollRect.transform, "Viewport");
            Transform content = FindDeep(viewport, "Content");

            scrollRect.viewport = viewport as RectTransform;
            scrollRect.content = content as RectTransform;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            Scrollbar scrollbar = root.GetComponentInChildren<Scrollbar>(true);
            if (scrollbar != null)
                scrollRect.verticalScrollbar = scrollbar;
        }

        private void ConfigureContentLayout()
        {
            if (scrollRect == null || scrollRect.content == null)
                return;

            RectTransform content = scrollRect.content;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);

            VerticalLayoutGroup contentLayout =
                GetOrAdd<VerticalLayoutGroup>(content.gameObject);
            contentLayout.padding = new RectOffset(24, 24, 22, 22);
            contentLayout.spacing = 14f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter fitter =
                GetOrAdd<ContentSizeFitter>(content.gameObject);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < content.childCount; i++)
            {
                RectTransform section = content.GetChild(i) as RectTransform;
                if (section == null ||
                    !section.name.ToLowerInvariant().Contains("section"))
                    continue;

                VerticalLayoutGroup sectionLayout =
                    GetOrAdd<VerticalLayoutGroup>(section.gameObject);
                sectionLayout.padding = new RectOffset(8, 8, 4, 4);
                sectionLayout.spacing = 8f;
                sectionLayout.childControlWidth = true;
                sectionLayout.childControlHeight = true;
                sectionLayout.childForceExpandWidth = true;
                sectionLayout.childForceExpandHeight = false;

                ContentSizeFitter oldFitter =
                    section.GetComponent<ContentSizeFitter>();
                if (oldFitter != null)
                    Destroy(oldFitter);

                section.anchorMin = new Vector2(0f, 1f);
                section.anchorMax = new Vector2(1f, 1f);
                section.pivot = new Vector2(0.5f, 1f);
            }
        }

        private void EnsureControls()
        {
            // Chỉ lấy component có sẵn trong Hierarchy; không tạo lại control.
            sfxSlider ??= FindComponent<Slider>("SFXControl");
            masterSlider ??= FindComponent<Slider>("MasterControl");
            musicSlider ??= FindComponent<Slider>("MusicControl");
            languageDropdown ??= FindComponent<Dropdown>("LanguageControl");

            motionBlurButton ??= FindButton("MotionBlurButton");
            postButton ??= FindButton("PostProcessingButton");
            bloomButton ??= FindButton("BloomButton");
            shadowQualityButton ??= FindButton("ShadowQualityButton");

            ConfigureVolumeSlider(sfxSlider);
            ConfigureVolumeSlider(masterSlider);
            ConfigureVolumeSlider(musicSlider);
        }

        private void ConfigureVolumeSlider(Slider slider)
        {
            if (slider == null)
                return;

            RectTransform rect = slider.transform as RectTransform;
            if (rect != null)
            {
                // These rows use a Transform parent rather than a row
                // RectTransform, so percentage anchors collapse toward the
                // same point. Keep the original row offset and widen it.
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(360f, 44f);
                rect.anchoredPosition = new Vector2(320f, 0f);
            }

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            EnsureSliderVisuals(slider);
        }

        private T FindComponent<T>(string objectName) where T : Component
        {
            Transform found = FindDeep(root, objectName);
            return found != null ? found.GetComponent<T>() : null;
        }
        private Slider EnsureSlider(string rowName, string controlName)
        {
            Transform row = FindDeep(root, rowName)
                ?? FindDeepByPrefix(root, rowName);

            if (row == null)
                return null;

            RectTransform rowRect = EnsureRect(row);
            EnsureRowLabel(rowRect, rowName);

            Transform control =
                FindDirect(row, controlName) ?? CreateChild(row, controlName);

            RectTransform controlRect = EnsureRect(control);
            controlRect.anchorMin = new Vector2(0.52f, 0.5f);
            controlRect.anchorMax = new Vector2(0.96f, 0.5f);
            controlRect.sizeDelta = new Vector2(0f, 34f);
            controlRect.anchoredPosition = Vector2.zero;

            Slider slider = control.GetComponent<Slider>();
            if (slider == null)
                slider = control.gameObject.AddComponent<Slider>();

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            EnsureSliderVisuals(slider);
            return slider;
        }

        private Dropdown EnsureLanguageDropdown(
            string rowName, string controlName)
        {
            Transform row = FindDeep(root, rowName);
            if (row == null)
                return null;

            RectTransform rowRect = EnsureRect(row);
            EnsureRowLabel(rowRect, "Language");

            Transform control =
                FindDirect(row, controlName) ?? CreateChild(row, controlName);

            RectTransform rect = EnsureRect(control);
            rect.anchorMin = new Vector2(0.66f, 0.5f);
            rect.anchorMax = new Vector2(0.98f, 0.5f);
            rect.sizeDelta = new Vector2(0f, 54f);
            rect.anchoredPosition = Vector2.zero;

            Image background = GetOrAdd<Image>(control.gameObject);
            background.sprite = uiSprite;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.18f, 0.13f, 0.08f, 0.95f);

            Dropdown dropdown = control.GetComponent<Dropdown>();
            if (dropdown == null)
                dropdown = control.gameObject.AddComponent<Dropdown>();

            dropdown.targetGraphic = background;

            Text caption = FindExistingText(control);
            if (caption == null)
                caption = CreateText(control, "Caption", "English");

            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = Color.white;
            dropdown.captionText = caption;

            ConfigureDropdownTemplate(dropdown, control);

            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("English"));
            dropdown.options.Add(new Dropdown.OptionData("Español"));
            dropdown.options.Add(new Dropdown.OptionData("Français"));
            dropdown.options.Add(new Dropdown.OptionData("Dansk"));
            dropdown.RefreshShownValue();

            return dropdown;
        }

        private void EnsureSliderVisuals(Slider slider)
        {
            RectTransform sliderRect = slider.transform as RectTransform;
            if (sliderRect == null)
                return;

            // The authored hierarchy wraps the track graphics in a child
            // named Volume. That wrapper was zero-sized, so only the handle
            // remained visible at runtime.
            Transform visualRootTransform =
                FindDirect(sliderRect, "Volume") ?? sliderRect;
            if (visualRootTransform != sliderRect)
                Stretch(visualRootTransform as RectTransform, 0f);

            Transform backgroundTransform =
                FindDirect(sliderRect, "Background")
                ?? FindDeep(sliderRect, "Background")
                ?? CreateChild(sliderRect, "Background");

            Image background = GetOrAdd<Image>(backgroundTransform.gameObject);
            // Do not assign uiSprite from the parchment panel here. Keep the
            // slider's own track graphic from the scene/prefab.
            background.color = new Color(0.12f, 0.09f, 0.06f, 0.9f);
            Stretch(backgroundTransform as RectTransform, 0f);

            Transform fillArea =
                FindDirect(sliderRect, "Fill Area")
                ?? FindDeep(sliderRect, "Fill Area")
                ?? CreateChild(sliderRect, "Fill Area");
            Stretch(fillArea as RectTransform, 4f);

            Transform fillTransform =
                FindDirect(fillArea, "Fill")
                ?? FindDeep(fillArea, "Fill")
                ?? CreateChild(fillArea, "Fill");

            Image fill = GetOrAdd<Image>(fillTransform.gameObject);
            // Keep the existing fill graphic; only tune its color and layout.
            fill.color = new Color(0.95f, 0.62f, 0.18f, 1f);
            Stretch(fillTransform as RectTransform, 0f);

            Transform handleArea =
                FindDirect(sliderRect, "Handle Slide Area")
                ?? FindDeep(sliderRect, "Handle Slide Area")
                ?? CreateChild(sliderRect, "Handle Slide Area");
            Stretch(handleArea as RectTransform, 0f);

            Transform handleTransform =
                FindDirect(handleArea, "Handle")
                ?? FindDeep(handleArea, "Handle")
                ?? CreateChild(handleArea, "Handle");

            RectTransform handleRect = EnsureRect(handleTransform);
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.sizeDelta = new Vector2(28f, 42f);

            Image handle = GetOrAdd<Image>(handleTransform.gameObject);
            // Keep the existing handle graphic; only tune its color and size.
            handle.color = new Color(1f, 0.82f, 0.38f, 1f);

            slider.fillRect = fillTransform as RectTransform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
        }

        private void ConfigureDropdownTemplate(Dropdown dropdown, Transform host)
        {
            Transform templateTransform =
                FindDirect(host, "Template") ?? CreateChild(host, "Template");

            RectTransform template = EnsureRect(templateTransform);
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, 180f);

            Image templateImage = GetOrAdd<Image>(template.gameObject);
            templateImage.sprite = uiSprite;
            templateImage.type = Image.Type.Sliced;
            templateImage.color = new Color(0.12f, 0.09f, 0.06f, 0.98f);

            ScrollRect templateScroll =
                GetOrAdd<ScrollRect>(template.gameObject);
            templateScroll.horizontal = false;
            templateScroll.vertical = true;

            Transform viewportTransform =
                FindDirect(template, "Viewport")
                ?? CreateChild(template, "Viewport");
            RectTransform viewport = EnsureRect(viewportTransform);
            Stretch(viewport, 0f);
            GetOrAdd<RectMask2D>(viewport.gameObject);

            Transform contentTransform =
                FindDirect(viewport, "Content")
                ?? CreateChild(viewport, "Content");
            RectTransform content = EnsureRect(contentTransform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);

            VerticalLayoutGroup layout =
                GetOrAdd<VerticalLayoutGroup>(content.gameObject);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter =
                GetOrAdd<ContentSizeFitter>(content.gameObject);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Transform itemTransform =
                FindDirect(content, "Item") ?? CreateChild(content, "Item");
            RectTransform itemRect = EnsureRect(itemTransform);
            itemRect.sizeDelta = new Vector2(0f, 36f);

            Toggle itemToggle = GetOrAdd<Toggle>(itemTransform.gameObject);
            Image itemImage = GetOrAdd<Image>(itemTransform.gameObject);
            itemImage.sprite = uiSprite;
            itemImage.color = new Color(0.3f, 0.2f, 0.1f, 0.95f);
            itemToggle.targetGraphic = itemImage;

            Text itemText = FindExistingText(itemTransform);
            if (itemText == null)
                itemText = CreateText(itemTransform, "Item Label", "Option");

            Stretch(itemText.rectTransform, 8f);
            itemText.alignment = TextAnchor.MiddleCenter;
            itemText.color = Color.white;

            templateScroll.viewport = viewport;
            templateScroll.content = content;
            dropdown.template = template;
            dropdown.itemText = itemText;

            template.gameObject.SetActive(false);
        }

        

        

        private void CachePanelObjects()
        {
            List<GameObject> objects = new List<GameObject>();
            Transform[] descendants =
                root.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < descendants.Length; i++)
            {
                Transform candidate = descendants[i];

                if (candidate == root || candidate.gameObject == openObject)
                    continue;

                if (IsChildOf(candidate, openObject != null
                        ? openObject.transform
                        : null))
                    continue;

                if (HasTemplateAncestor(candidate))
                    continue;

                objects.Add(candidate.gameObject);
            }

            panelObjects = objects.ToArray();
        }

        private void BindButtons()
        {
            if (listenersBound)
                return;

            if (openButton != null)
                openButton.onClick.AddListener(OpenSettings);
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseSettings);

            if (motionBlurButton != null)
                motionBlurButton.onClick.AddListener(ToggleMotionBlur);
            if (postButton != null)
                postButton.onClick.AddListener(TogglePostProcessing);
            if (bloomButton != null)
                bloomButton.onClick.AddListener(ToggleBloom);
            if (shadowQualityButton != null)
                shadowQualityButton.onClick.AddListener(CycleShadowQuality);

            if (sfxSlider != null)
                sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            if (masterSlider != null)
                masterSlider.onValueChanged.AddListener(OnMasterChanged);
            if (musicSlider != null)
                musicSlider.onValueChanged.AddListener(OnMusicChanged);

            if (languageDropdown != null)
                languageDropdown.onValueChanged.AddListener(OnLanguageChanged);

            listenersBound = true;
        }

        private void OnSfxChanged(float value)
{
    if (applying) return;

    AudioManager.SetSfxVolume(value);
    PlayerPrefs.SetFloat(SfxKey, value);
    PlayerPrefs.Save();
}

private void OnMasterChanged(float value)
{
    if (applying) return;

    AudioManager.SetMasterVolume(value);
    PlayerPrefs.SetFloat(MasterKey, value);
    PlayerPrefs.Save();
}

private void OnMusicChanged(float value)
{
    if (applying) return;

    AudioManager.SetMusicVolume(value);
    PlayerPrefs.SetFloat(MusicKey, value);
    PlayerPrefs.Save();
}

private void OnLanguageChanged(int value)
{
    if (applying) return;

    PlayerPrefs.SetInt(LanguageKey, value);
    PlayerPrefs.Save();
}

        private void ToggleMotionBlur()
        {
            motionBlurEnabled = !motionBlurEnabled;
            ApplyGraphicsSettings();
            SaveGraphicsSettings();
        }

        private void TogglePostProcessing()
        {
            postEnabled = !postEnabled;
            ApplyGraphicsSettings();
            SaveGraphicsSettings();
        }

        private void ToggleBloom()
        {
            bloomEnabled = !bloomEnabled;
            ApplyGraphicsSettings();
            SaveGraphicsSettings();
        }

        private void CycleShadowQuality()
        {
            // Keep the requested order: Medium -> High -> Low -> Off.
            shadowQualityLevel = shadowQualityLevel switch
            {
                2 => 3,
                3 => 1,
                1 => 0,
                _ => 2
            };
            ApplyGraphicsSettings();
            SaveGraphicsSettings();
        }

        private void SaveGraphicsSettings()
        {
            PlayerPrefs.SetInt(MotionBlurKey, motionBlurEnabled ? 1 : 0);
            PlayerPrefs.SetInt(PostKey, postEnabled ? 1 : 0);
            PlayerPrefs.SetInt(BloomKey, bloomEnabled ? 1 : 0);
            PlayerPrefs.SetInt(ShadowKeyV2, shadowQualityLevel);
            PlayerPrefs.Save();
        }

        private void OpenSettings()
        {
            LoadSettings();
            ShowSettings(true);

            Canvas.ForceUpdateCanvases();
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;

            if (EventSystem.current != null && closeButton != null)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        private void CloseSettings()
        {
            ShowSettings(false);
        }

        private void ShowSettings(bool visible)
        {
            if (panelObjects != null)
            {
                for (int i = 0; i < panelObjects.Length; i++)
                {
                    if (panelObjects[i] != null)
                        panelObjects[i].SetActive(visible);
                }
            }

            if (pageObject != null)
                pageObject.SetActive(visible);
            if (scrollbarObject != null)
                scrollbarObject.SetActive(visible);
            if (headerObject != null)
                headerObject.SetActive(visible);
            if (descriptionObject != null)
                descriptionObject.SetActive(visible);
       
            if (closeButton != null)
                closeButton.gameObject.SetActive(visible);
            if (openObject != null)
                openObject.SetActive(!visible);
        }

        private void LoadSettings()
        {
            applying = true;

            if (masterSlider != null)
                masterSlider.SetValueWithoutNotify(
                    PlayerPrefs.GetFloat(MasterKey, AudioManager.MasterVolume));
            if (musicSlider != null)
                musicSlider.SetValueWithoutNotify(
                    PlayerPrefs.GetFloat(MusicKey, AudioManager.MusicVolume));
            if (sfxSlider != null)
                sfxSlider.SetValueWithoutNotify(
                    PlayerPrefs.GetFloat(SfxKey, AudioManager.SfxVolume));

            motionBlurEnabled = PlayerPrefs.GetInt(MotionBlurKey, 1) == 1;
            postEnabled = PlayerPrefs.GetInt(PostKey, 1) == 1;
            bloomEnabled = PlayerPrefs.GetInt(BloomKey, 1) == 1;
            int storedShadowQuality;
            if (PlayerPrefs.HasKey(ShadowKeyV2))
            {
                storedShadowQuality = PlayerPrefs.GetInt(ShadowKeyV2, 2);
            }
            else if (PlayerPrefs.HasKey(ShadowKey))
            {
                // The old version used 0=Low, 1=Medium, 2=High.
                // Convert it once to the new four-state representation.
                storedShadowQuality = PlayerPrefs.GetInt(ShadowKey, 1) switch
                {
                    0 => 1,
                    1 => 2,
                    _ => 3
                };
            }
            else
            {
                storedShadowQuality = 2;
            }

            shadowQualityLevel = Mathf.Clamp(storedShadowQuality, 0, 3);

            if (languageDropdown != null && languageDropdown.options.Count > 0)
            {
                languageDropdown.SetValueWithoutNotify(
                    Mathf.Clamp(
                        PlayerPrefs.GetInt(LanguageKey, 0),
                        0,
                        languageDropdown.options.Count - 1));
                languageDropdown.RefreshShownValue();
            }

            applying = false;
            ApplyAudioSettings();
            ApplyGraphicsSettings();
        }

        
        

        private void ApplyAudioSettings()
        {
            AudioManager.SetMasterVolume(
                masterSlider != null ? masterSlider.value : 1f);
            AudioManager.SetMusicVolume(
                musicSlider != null ? musicSlider.value : 1f);
            AudioManager.SetSfxVolume(
                sfxSlider != null ? sfxSlider.value : 1f);
        }

        private void ApplyGraphicsSettings()
        {
            UnityEngine.Camera[] cameras =
                FindObjectsByType<UnityEngine.Camera>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);

            for (int i = 0; i < cameras.Length; i++)
            {
                UniversalAdditionalCameraData cameraData =
                    cameras[i].GetComponent<UniversalAdditionalCameraData>();

                if (cameraData != null)
                    cameraData.renderPostProcessing = postEnabled;
            }

            Volume[] volumes =
                FindObjectsByType<Volume>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);

            for (int i = 0; i < volumes.Length; i++)
            {
                VolumeProfile profile = volumes[i].profile;
                if (profile == null)
                    continue;

                if (profile.TryGet(out MotionBlur blur))
                    blur.active = postEnabled && motionBlurEnabled;

                if (profile.TryGet(out Bloom bloom))
                    bloom.active = postEnabled && bloomEnabled;
            }

            switch (Mathf.Clamp(shadowQualityLevel, 0, 3))
            {
                case 0: // Off
                    QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                    QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = 0f;
                    break;
                case 1: // Low
                    QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.shadowDistance = 75f;
                    break;
                case 2: // Medium
                    QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Medium;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.shadowDistance = 125f;
                    break;
                default: // High
                    QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.shadowDistance = 200f;
                    break;
            }

            UpdateGraphicsButtonLabels();
        }

        private void UpdateGraphicsButtonLabels()
        {
            SetButtonText(
                motionBlurButton, motionBlurEnabled ? "ON" : "OFF");
            SetButtonText(
                postButton, postEnabled ? "ON" : "OFF");
            SetButtonText(
                bloomButton, bloomEnabled ? "ON" : "OFF");

            string[] qualityNames = { "OFF", "LOW", "MEDIUM", "HIGH" };
            SetButtonText(
                shadowQualityButton,
                qualityNames[Mathf.Clamp(shadowQualityLevel, 0, 3)]);

            SetButtonColor(motionBlurButton, motionBlurEnabled);
            SetButtonColor(postButton, postEnabled);
            SetButtonColor(bloomButton, bloomEnabled);
            SetButtonColor(shadowQualityButton, shadowQualityLevel != 0);
        }

        private static void SetButtonText(Button button, string value)
        {
            if (button == null)
                return;

            TMP_Text tmpLabel = button.GetComponentInChildren<TMP_Text>(true);
            if (tmpLabel != null)
            {
                tmpLabel.text = value;
                return;
            }

            Text legacyLabel = button.GetComponentInChildren<Text>(true);
            if (legacyLabel != null)
                legacyLabel.text = value;
        }

        private static void SetButtonColor(Button button, bool enabled)
        {
            if (button == null)
                return;

            Image image = button.targetGraphic as Image;
            if (image == null)
                image = button.GetComponent<Image>();

            if (image != null)
            {
                image.color = enabled
                    ? new Color(0.65f, 0.42f, 0.12f, 1f)
                    : new Color(0.18f, 0.13f, 0.08f, 0.95f);
            }
        }

        private void SetRow(string rowName, float height)
        {
            Transform row = FindDeep(root, rowName);
            if (row == null)
                return;

            RectTransform rect = EnsureRect(row);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);

            LayoutElement element = GetOrAdd<LayoutElement>(row.gameObject);
            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleHeight = 0f;
        }

        private void EnsureRowLabel(RectTransform row, string value)
        {
            Text label = FindExistingText(row);

            if (label == null || label.transform == row)
                label = CreateText(row, "Label", value);

            if (string.IsNullOrWhiteSpace(label.text) || label.name == "Label")
                label.text = value;

            label.alignment = TextAnchor.MiddleLeft;
            label.color = Color.white;
            label.fontSize = Mathf.Max(18, label.fontSize);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            label.rectTransform.offsetMin = new Vector2(18f, 0f);
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private Text CreateText(Transform parent, string objectName, string value)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Text text = go.AddComponent<Text>();
            text.font = uiFont;
            text.text = value;
            text.fontSize = 22;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            if (rect == null)
                return;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static RectTransform EnsureRect(Transform target)
        {
            if (target == null)
                return null;

            RectTransform rect = target as RectTransform;
            return rect != null
                ? rect
                : target.gameObject.AddComponent<RectTransform>();
        }

        private static Transform CreateChild(Transform parent, string objectName)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static Text FindExistingText(Transform target)
        {
            return target == null
                ? null
                : target.GetComponentInChildren<Text>(true);
        }

        private static Sprite FindExistingSprite(Transform target)
        {
            if (target == null)
                return null;

            Image[] images = target.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null && images[i].sprite != null)
                    return images[i].sprite;
            }

            return null;
        }

        private static Transform FindDirect(Transform parent, string objectName)
        {
            if (parent == null)
                return null;

            string wanted = objectName.Trim();

            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name.Trim() == wanted)
                    return parent.GetChild(i);
            }

            return null;
        }

        private static Transform FindDeep(Transform current, string objectName)
        {
            if (current == null)
                return null;

            if (current.name.Trim() == objectName.Trim())
                return current;

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindDeep(current.GetChild(i), objectName);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static Transform FindDeepByPrefix(
            Transform current, string prefix)
        {
            if (current == null || string.IsNullOrWhiteSpace(prefix))
                return null;

            if (current.name.Trim().StartsWith(
                    prefix.Trim(), StringComparison.OrdinalIgnoreCase))
                return current;

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindDeepByPrefix(current.GetChild(i), prefix);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static bool IsChildOf(
            Transform candidate, Transform possibleParent)
        {
            if (candidate == null || possibleParent == null)
                return false;

            Transform current = candidate.parent;
            while (current != null)
            {
                if (current == possibleParent)
                    return true;
                current = current.parent;
            }

            return false;
        }

        private static bool HasTemplateAncestor(Transform candidate)
        {
            Transform current = candidate.parent;
            while (current != null)
            {
                if (current.name.Trim().Equals(
                        "Template", StringComparison.OrdinalIgnoreCase))
                    return true;

                current = current.parent;
            }

            return candidate.name.Trim().Equals(
                "Template", StringComparison.OrdinalIgnoreCase);
        }
    }
}
