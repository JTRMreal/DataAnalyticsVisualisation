#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace JasonLodge.DataAnalyticsVisualisation.Editor
{
    // Summary: Scene view analytics visualiser overlay.
    // Uses Unity's overlay system so it can live directly in the Scene view and be moved like other Scene overlays.
    // Rebuilds its UI after source changes and uses per-session visualisation settings.
    [Overlay(typeof(SceneView), "DAV Visualiser")]
    public class DAV_SceneVisualiserOverlay : Overlay
    {
        private static DAV_VisualisationState state;
        private static bool registeredSceneGui;
        private static VisualElement rootElement;

        private static HoveredEventData hoveredEvent;
        private static DAV_ImportedSessionDatabase.ImportedLoggedEventData currentHoverCandidate;
        private static double hoverCandidateStartTime;

        private class HoveredEventData
        {
            public DAV_ImportedSessionDatabase.ImportedLoggedEventData entry;
            public Color color;
        }

        public override VisualElement CreatePanelContent()
        {
            EnsureStateExists();
            EnsureSceneGuiRegistered();

            rootElement = new VisualElement();
            rootElement.style.minWidth = 320f;
            rootElement.style.paddingLeft = 6f;
            rootElement.style.paddingRight = 6f;
            rootElement.style.paddingTop = 4f;
            rootElement.style.paddingBottom = 6f;

            RebuildOverlay();

            return rootElement;
        }

        private static void EnsureStateExists()
        {
            if (state != null) { return; }
            state = ScriptableObject.CreateInstance<DAV_VisualisationState>();
        }

        private static void EnsureSceneGuiRegistered()
        {
            if (registeredSceneGui) { return; }
            SceneView.duringSceneGui += OnSceneGUI;
            registeredSceneGui = true;
        }

        private static void RebuildOverlay()
        {
            if (rootElement == null) { return; }

            rootElement.Clear();

            AddSourceSection(rootElement);
            AddFilterSection(rootElement);
            AddDisplaySection(rootElement);
            AddInfoSection(rootElement);
        }

        private static void AddSourceSection(VisualElement root)
        {
            Foldout foldout = new Foldout();
            foldout.text = "Source";
            foldout.value = state.ShowSourceSection;
            foldout.RegisterValueChangedCallback(evt => state.ShowSourceSection = evt.newValue);

            ObjectField settingsField = new ObjectField("Settings");
            settingsField.objectType = typeof(DAV_Settings);
            settingsField.allowSceneObjects = false;
            settingsField.value = state.Settings;
            settingsField.RegisterValueChangedCallback(evt =>
            {
                state.SetSettings(evt.newValue as DAV_Settings);
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            foldout.Add(settingsField);

            TextField xmlPathField = new TextField("XML File");
            xmlPathField.value = state.XmlFilePath;
            xmlPathField.RegisterValueChangedCallback(evt => state.XmlFilePath = evt.newValue);
            foldout.Add(xmlPathField);

            VisualElement buttonRowA = new VisualElement();
            buttonRowA.style.flexDirection = FlexDirection.Row;

            Button browseButton = new Button(() =>
            {
                string path = EditorUtility.OpenFilePanel("Open Session Database XML", Application.dataPath, "xml");
                if (string.IsNullOrWhiteSpace(path)) { return; }

                state.XmlFilePath = path;
                xmlPathField.SetValueWithoutNotify(path);
                ResetHoverState();
                SceneView.RepaintAll();
            });
            browseButton.text = "Browse";
            browseButton.style.flexGrow = 1f;
            buttonRowA.Add(browseButton);

            Button loadButton = new Button(() =>
            {
                if (!state.Reload())
                {
                    Debug.LogWarning("DAV Visualiser failed to load XML.");
                }

                state.ValidateSelection();
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            loadButton.text = "Load XML";
            loadButton.style.flexGrow = 1f;
            buttonRowA.Add(loadButton);

            Button mergeButton = new Button(() =>
            {
                string path = EditorUtility.OpenFilePanel("Merge Session Database XML", Application.dataPath, "xml");
                if (string.IsNullOrWhiteSpace(path)) { return; }

                if (!state.MergeImportedDataFromFile(path))
                {
                    Debug.LogWarning("DAV Visualiser failed to merge XML.");
                }

                state.ValidateSelection();
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            mergeButton.text = "Merge XML";
            mergeButton.style.flexGrow = 1f;
            buttonRowA.Add(mergeButton);

            foldout.Add(buttonRowA);

            VisualElement buttonRowB = new VisualElement();
            buttonRowB.style.flexDirection = FlexDirection.Row;

            Button refreshButton = new Button(() =>
            {
                state.ValidateSelection();
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            refreshButton.text = "Refresh";
            refreshButton.style.flexGrow = 1f;
            buttonRowB.Add(refreshButton);

            Button clearButton = new Button(() =>
            {
                state.ClearImportedData();
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            clearButton.text = "Clear";
            clearButton.style.flexGrow = 1f;
            buttonRowB.Add(clearButton);

            foldout.Add(buttonRowB);
            root.Add(foldout);
        }

        private static void AddFilterSection(VisualElement root)
        {
            Foldout foldout = new Foldout();
            foldout.text = "Filters";
            foldout.value = state.ShowFilterSection;
            foldout.RegisterValueChangedCallback(evt => state.ShowFilterSection = evt.newValue);

            PopupField<string> sessionPopup = new PopupField<string>("Session", BuildSessionOptions(), GetSessionPopupIndex());
            sessionPopup.RegisterValueChangedCallback(evt =>
            {
                List<string> options = BuildSessionOptions();
                int selected = options.IndexOf(evt.newValue);
                state.SelectedSessionIndex = selected <= 0 ? -1 : selected - 1;
                state.ValidateSelection();
                ResetHoverState();
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            foldout.Add(sessionPopup);

            DAV_SessionVisualisationSettings sessionSettings = state.GetSelectedSessionSettings();

            if (sessionSettings == null)
            {
                if (state.ShowHelpBoxes)
                {
                    foldout.Add(new HelpBox("Select a single session to edit its display settings.", HelpBoxMessageType.Info));
                }
                root.Add(foldout);
                return;
            }

            PopupField<string> eventPopup = new PopupField<string>("Event Filter", BuildEventOptions(sessionSettings), GetEventPopupIndex(sessionSettings));
            eventPopup.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.selectedEventId = evt.newValue == "All" ? string.Empty : evt.newValue;

                if (string.IsNullOrWhiteSpace(sessionSettings.selectedEventId))
                {
                    sessionSettings.selectedVariableName = string.Empty;
                }

                ResetHoverState();
                RebuildOverlay();
                RegeneratePointCloud();
                SceneView.RepaintAll();
            });
            foldout.Add(eventPopup);

            PopupField<string> variablePopup = new PopupField<string>("Variable Colour Key", BuildVariableOptions(sessionSettings), GetVariablePopupIndex(sessionSettings));
            variablePopup.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.selectedVariableName = evt.newValue == "None" ? string.Empty : evt.newValue;
                ResetHoverState();
                RebuildOverlay();
                RegeneratePointCloud();
                SceneView.RepaintAll();
            });
            foldout.Add(variablePopup);

            root.Add(foldout);
        }

        private static void AddDisplaySection(VisualElement root)
        {
            Foldout foldout = new Foldout();
            foldout.text = "Display";
            foldout.value = state.ShowDisplaySection;
            foldout.RegisterValueChangedCallback(evt => state.ShowDisplaySection = evt.newValue);

            ObjectField visualiserField = new ObjectField("Visualiser");
            visualiserField.objectType = typeof(DAV_PointCloudVisualiser);
            visualiserField.allowSceneObjects = true;
            visualiserField.value = state.PointCloudVisualiser;
            visualiserField.RegisterValueChangedCallback(evt =>
            {
                state.PointCloudVisualiser = evt.newValue as DAV_PointCloudVisualiser;
                SceneView.RepaintAll();
            });
            foldout.Add(visualiserField);

            DAV_SessionVisualisationSettings sessionSettings = state.GetSelectedSessionSettings();

            if (sessionSettings == null)
            {
                root.Add(foldout);
                return;
            }

            Toggle enabledToggle = new Toggle("Enabled");
            enabledToggle.value = sessionSettings.enabled;
            enabledToggle.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.enabled = evt.newValue;
                RegeneratePointCloud();
                ResetHoverState();
                SceneView.RepaintAll();
            });
            foldout.Add(enabledToggle);

            EnumField colourModeField = new EnumField("Colour Mode", sessionSettings.colourMode);
            colourModeField.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.colourMode = (DAV_VisualisationState.DAV_ColourMode)evt.newValue;
                RegeneratePointCloud();
                ResetHoverState();
                SceneView.RepaintAll();
            });
            foldout.Add(colourModeField);

            Slider pointSizeSlider = new Slider("Point Size", 0.01f, 2f);
            pointSizeSlider.value = sessionSettings.pointSize;
            pointSizeSlider.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.pointSize = evt.newValue;
                RegeneratePointCloud();
                SceneView.RepaintAll();
            });
            foldout.Add(pointSizeSlider);

            Slider intensitySlider = new Slider("Point Intensity", 0.01f, 10f);
            intensitySlider.value = sessionSettings.pointIntensity;
            intensitySlider.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.pointIntensity = evt.newValue;
                RegeneratePointCloud();
                SceneView.RepaintAll();
            });
            foldout.Add(intensitySlider);

            Toggle labelsToggle = new Toggle("Reveal Labels");
            labelsToggle.value = sessionSettings.drawLabels;
            labelsToggle.RegisterValueChangedCallback(evt =>
            {
                sessionSettings.drawLabels = evt.newValue;
                ResetHoverState();
                SceneView.RepaintAll();
            });
            foldout.Add(labelsToggle);

            Slider revealDelaySlider = new Slider("Label Delay", 0.1f, 2f);
            revealDelaySlider.value = state.LabelRevealDelay;
            revealDelaySlider.RegisterValueChangedCallback(evt =>
            {
                state.LabelRevealDelay = evt.newValue;
                ResetHoverState();
            });
            foldout.Add(revealDelaySlider);

            Slider worldDistanceSlider = new Slider("Label Distance", 1f, 30f);
            worldDistanceSlider.value = state.LabelWorldDistance;
            worldDistanceSlider.RegisterValueChangedCallback(evt =>
            {
                state.LabelWorldDistance = evt.newValue;
                ResetHoverState();
            });
            foldout.Add(worldDistanceSlider);

            Slider screenRadiusSlider = new Slider("Label Screen Radius", 20f, 300f);
            screenRadiusSlider.value = state.LabelScreenRadius;
            screenRadiusSlider.RegisterValueChangedCallback(evt =>
            {
                state.LabelScreenRadius = evt.newValue;
                ResetHoverState();
            });
            foldout.Add(screenRadiusSlider);

            VisualElement buttonRow = new VisualElement();
            buttonRow.style.flexDirection = FlexDirection.Row;

            Button generateButton = new Button(() =>
            {
                GeneratePointCloud();
            });
            generateButton.text = "Generate";
            generateButton.style.flexGrow = 1f;
            buttonRow.Add(generateButton);

            Button clearButton = new Button(() =>
            {
                if (state.PointCloudVisualiser != null)
                {
                    state.PointCloudVisualiser.ClearPoints();
                }

                ResetHoverState();
                SceneView.RepaintAll();
            });
            clearButton.text = "Clear";
            clearButton.style.flexGrow = 1f;
            buttonRow.Add(clearButton);

            foldout.Add(buttonRow);

            if (state.ShowHelpBoxes)
            {
                HelpBox helpBox = new HelpBox("Colour mode affects both generated point cloud data and label preview colours. Doesn't generate point if variable is not in event data.", HelpBoxMessageType.Info);
                foldout.Add(helpBox);
            }

            root.Add(foldout);
        }

        private static void AddInfoSection(VisualElement root)
        {
            Foldout foldout = new Foldout();
            foldout.text = "Info";
            foldout.value = state.ShowInfoSection;
            foldout.RegisterValueChangedCallback(evt => state.ShowInfoSection = evt.newValue);

            DAV_ImportedSessionDatabase db = state.ImportedDatabase;

            if (db != null)
            {
                foldout.Add(new Label($"Database Id: {(string.IsNullOrWhiteSpace(db.databaseId) ? "-" : db.databaseId)}"));
                foldout.Add(new Label($"Sessions: {db.GetSessionCount()}"));
                foldout.Add(new Label($"Events: {db.GetEventCount()}"));
                foldout.Add(new Label($"Source File: {(string.IsNullOrWhiteSpace(db.sourceFilePath) ? "-" : db.sourceFilePath)}"));
            }
            else
            {
                foldout.Add(new Label("No XML loaded."));
            }

            DAV_SessionVisualisationSettings sessionSettings = state.GetSelectedSessionSettings();

            if (sessionSettings != null)
            {
                foldout.Add(new Label($"Selected Session Event Filter: {(string.IsNullOrWhiteSpace(sessionSettings.selectedEventId) ? "All" : sessionSettings.selectedEventId)}"));
                foldout.Add(new Label($"Selected Session Colour Mode: {sessionSettings.colourMode}"));
            }

            if (state.PointCloudVisualiser != null)
            {
                foldout.Add(new Label($"Point Cloud Count: {state.PointCloudVisualiser.CurrentPointCount}"));
            }

            Toggle helpBoxesToggle = new Toggle("Show Help Boxes");
            helpBoxesToggle.value = state.ShowHelpBoxes;
            helpBoxesToggle.RegisterValueChangedCallback(evt =>
            {
                state.ShowHelpBoxes = evt.newValue;
                RebuildOverlay();
                SceneView.RepaintAll();
            });
            foldout.Add(helpBoxesToggle);

            root.Add(foldout);
        }

        private static void GeneratePointCloud()
        {
            if (state == null)
            {
                Debug.LogWarning("DAV Visualiser could not generate point cloud because state is missing.");
                return;
            }

            if (state.ImportedDatabase == null)
            {
                Debug.LogWarning("DAV Visualiser could not generate point cloud because no XML database is loaded.");
                return;
            }

            if (state.PointCloudVisualiser == null)
            {
                Debug.LogWarning("DAV Visualiser could not generate point cloud because no DAV_PointCloudVisualiser is assigned.");
                return;
            }

            DAV_SessionVisualisationSettings sessionSettings = state.GetSelectedSessionSettings();

            if (sessionSettings == null)
            {
                Debug.LogWarning("DAV Visualiser could not generate point cloud because no single session is selected.");
                return;
            }

            DAV_ImportedSessionDatabase.ImportedSessionData selectedSession = state.GetSelectedSession();

            if (selectedSession == null)
            {
                Debug.LogWarning("DAV Visualiser could not generate point cloud because the selected session is invalid.");
                return;
            }

            DAV_ImportedSessionDatabase singleSessionDatabase = new DAV_ImportedSessionDatabase
            {
                databaseId = state.ImportedDatabase.databaseId,
                createdAtUtc = state.ImportedDatabase.createdAtUtc,
                lastUpdatedUtc = state.ImportedDatabase.lastUpdatedUtc,
                sourceFilePath = state.ImportedDatabase.sourceFilePath
            };

            singleSessionDatabase.sessions.Add(selectedSession);

            List<DAV_VisualisationPoint> points = DAV_PointCloudBuilder.BuildPoints(
                singleSessionDatabase,
                state.Settings,
                0,
                sessionSettings.selectedEventId,
                sessionSettings.colourMode,
                sessionSettings.selectedVariableName,
                sessionSettings.pointSize,
                sessionSettings.pointIntensity
            );

            state.PointCloudVisualiser.ApplyPoints(points);
            ResetHoverState();
            SceneView.RepaintAll();
        }

        private static void RegeneratePointCloud()
        {
            if (state == null || state.ImportedDatabase == null || state.PointCloudVisualiser == null) { return; }
            if (state.GetSelectedSessionSettings() == null) { return; }
            GeneratePointCloud();
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            if (state == null) { return; }
            if (state.ImportedDatabase == null || state.ImportedDatabase.sessions == null) { return; }

            DAV_SessionVisualisationSettings sessionSettings = state.GetSelectedSessionSettings();
            if (sessionSettings == null || !sessionSettings.enabled) { return; }

            UpdateHoveredEvent(sceneView, sessionSettings);
            DrawHoveredLabel(sceneView, sessionSettings);
        }

        private static void UpdateHoveredEvent(SceneView sceneView, DAV_SessionVisualisationSettings sessionSettings)
        {
            if (sessionSettings == null || !sessionSettings.drawLabels)
            {
                ResetHoverState();
                return;
            }

            Camera cam = sceneView.camera;

            if (cam == null)
            {
                ResetHoverState();
                return;
            }

            DAV_ImportedSessionDatabase.ImportedSessionData selectedSession = state.GetSelectedSession();

            if (selectedSession == null || selectedSession.loggedEvents == null)
            {
                ResetHoverState();
                return;
            }

            Vector2 screenCentre = new Vector2(sceneView.position.width * 0.5f, sceneView.position.height * 0.5f);

            DAV_ImportedSessionDatabase.ImportedLoggedEventData bestEntry = null;
            Color bestColor = Color.white;
            float bestScore = float.MaxValue;

            for (int e = 0; e < selectedSession.loggedEvents.Count; e++)
            {
                DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = selectedSession.loggedEvents[e];
                if (entry == null || !entry.hasPosition) { continue; }
                if (!string.IsNullOrWhiteSpace(sessionSettings.selectedEventId) && entry.eventId != sessionSettings.selectedEventId) { continue; }

                float worldDistance = Vector3.Distance(cam.transform.position, entry.worldPosition);
                if (worldDistance > state.LabelWorldDistance) { continue; }

                Vector3 guiPoint = HandleUtility.WorldToGUIPoint(entry.worldPosition);
                if (guiPoint.z < 0f) { continue; }

                float screenDistance = Vector2.Distance(new Vector2(guiPoint.x, guiPoint.y), screenCentre);
                if (screenDistance > state.LabelScreenRadius) { continue; }

                float score = screenDistance + (worldDistance * 10f);
                if (score >= bestScore) { continue; }

                bestScore = score;
                bestEntry = entry;
                bestColor = GetDrawColor(entry, sessionSettings);
            }

            if (bestEntry == null)
            {
                ResetHoverState();
                return;
            }

            if (currentHoverCandidate != bestEntry)
            {
                currentHoverCandidate = bestEntry;
                hoverCandidateStartTime = EditorApplication.timeSinceStartup;
                hoveredEvent = null;
                return;
            }

            if (hoveredEvent == null && EditorApplication.timeSinceStartup - hoverCandidateStartTime >= state.LabelRevealDelay)
            {
                hoveredEvent = new HoveredEventData
                {
                    entry = bestEntry,
                    color = bestColor
                };

                SceneView.RepaintAll();
            }
        }

        private static void DrawHoveredLabel(SceneView sceneView, DAV_SessionVisualisationSettings sessionSettings)
        {
            if (sessionSettings == null || !sessionSettings.drawLabels || hoveredEvent == null || hoveredEvent.entry == null) { return; }

            DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = hoveredEvent.entry;
            Vector2 guiPoint = HandleUtility.WorldToGUIPoint(entry.worldPosition);

            if (guiPoint.y < 0f || guiPoint.y > sceneView.position.height || guiPoint.x < 0f || guiPoint.x > sceneView.position.width) { return; }

            Handles.BeginGUI();

            GUIStyle boxStyle = new GUIStyle(EditorStyles.helpBox);
            boxStyle.richText = true;
            boxStyle.alignment = TextAnchor.UpperLeft;
            boxStyle.wordWrap = true;
            boxStyle.fontSize = 11;

            GUIStyle labelStyle = new GUIStyle(EditorStyles.label);
            labelStyle.richText = true;
            labelStyle.wordWrap = true;
            labelStyle.normal.textColor = Color.white;

            string text = BuildHoveredLabelText(entry);
            float width = 340f;
            float height = Mathf.Max(95f, labelStyle.CalcHeight(new GUIContent(text), width - 16f) + 16f);

            Rect rect = new Rect(guiPoint.x + 18f, guiPoint.y - (height * 0.5f), width, height);

            Color prevColor = GUI.color;
            GUI.color = new Color(hoveredEvent.color.r, hoveredEvent.color.g, hoveredEvent.color.b, 0.18f);
            GUI.Box(rect, GUIContent.none, boxStyle);
            GUI.color = prevColor;

            Rect innerRect = new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f);
            GUI.Label(innerRect, text, labelStyle);

            Handles.EndGUI();
        }

        private static string BuildHoveredLabelText(DAV_ImportedSessionDatabase.ImportedLoggedEventData entry)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine($"<b>Event:</b> {entry.eventId}");
            sb.AppendLine($"<b>Session:</b> {entry.sessionId}");
            sb.AppendLine($"<b>Scene:</b> {entry.sceneName}");

            if (!string.IsNullOrWhiteSpace(entry.objectName))
            {
                sb.AppendLine($"<b>Object:</b> {entry.objectName}");
            }

            sb.AppendLine($"<b>Time:</b> {entry.timeSinceSessionStart:0.00}s");
            sb.AppendLine($"<b>UTC:</b> {entry.timestampUtc}");
            sb.AppendLine($"<b>Position:</b> {entry.worldPosition.x:0.00}, {entry.worldPosition.y:0.00}, {entry.worldPosition.z:0.00}");

            if (entry.variables != null && entry.variables.Count > 0)
            {
                sb.AppendLine("<b>Variables:</b>");

                for (int i = 0; i < entry.variables.Count; i++)
                {
                    DAV_ImportedSessionDatabase.ImportedEventVar varData = entry.variables[i];
                    if (varData == null) { continue; }
                    sb.AppendLine($"• {varData.variableName}: {varData.GetValueAsString()}");
                }
            }

            return sb.ToString();
        }

        private static void ResetHoverState()
        {
            hoveredEvent = null;
            currentHoverCandidate = null;
            hoverCandidateStartTime = 0d;
        }

        private static List<string> BuildSessionOptions()
        {
            List<string> options = new List<string> { "All" };

            DAV_ImportedSessionDatabase db = state.ImportedDatabase;
            if (db == null || db.sessions == null) { return options; }

            for (int i = 0; i < db.sessions.Count; i++)
            {
                DAV_ImportedSessionDatabase.ImportedSessionData session = db.sessions[i];
                options.Add(session != null && !string.IsNullOrWhiteSpace(session.sessionId) ? session.sessionId : $"Session {i}");
            }

            return options;
        }

        private static List<string> BuildEventOptions(DAV_SessionVisualisationSettings sessionSettings)
        {
            List<string> options = new List<string> { "All" };

            DAV_ImportedSessionDatabase.ImportedSessionData selectedSession = state.GetSelectedSession();
            if (selectedSession == null || selectedSession.loggedEvents == null) { return options; }

            if (state.Settings != null)
            {
                HashSet<string> validIds = new HashSet<string>();

                for (int e = 0; e < selectedSession.loggedEvents.Count; e++)
                {
                    DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = selectedSession.loggedEvents[e];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.eventId)) { continue; }
                    validIds.Add(entry.eventId);
                }

                IReadOnlyList<DAV_EventDefinition> defs = state.Settings.EventDefinitions;

                for (int i = 0; i < defs.Count; i++)
                {
                    DAV_EventDefinition def = defs[i];
                    if (def == null || string.IsNullOrWhiteSpace(def.EventId)) { continue; }
                    if (!validIds.Contains(def.EventId)) { continue; }
                    options.Add(def.EventId);
                }

                return options;
            }

            HashSet<string> eventIds = new HashSet<string>();

            for (int e = 0; e < selectedSession.loggedEvents.Count; e++)
            {
                DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = selectedSession.loggedEvents[e];
                if (entry == null || string.IsNullOrWhiteSpace(entry.eventId)) { continue; }
                eventIds.Add(entry.eventId);
            }

            foreach (string eventId in eventIds)
            {
                options.Add(eventId);
            }

            return options;
        }

        private static List<string> BuildVariableOptions(DAV_SessionVisualisationSettings sessionSettings)
        {
            List<string> options = new List<string> { "None" };

            DAV_EventDefinition def = GetSelectedEventDefinition(sessionSettings);
            if (def == null) { return options; }

            IReadOnlyList<DAV_EventVarDefinition> vars = def.Variables;

            for (int i = 0; i < vars.Count; i++)
            {
                DAV_EventVarDefinition varDef = vars[i];
                if (varDef == null || string.IsNullOrWhiteSpace(varDef.variableName)) { continue; }
                options.Add(varDef.variableName);
            }

            return options;
        }

        private static int GetSessionPopupIndex()
        {
            if (state.SelectedSessionIndex < 0) { return 0; }
            return state.SelectedSessionIndex + 1;
        }

        private static int GetEventPopupIndex(DAV_SessionVisualisationSettings sessionSettings)
        {
            List<string> options = BuildEventOptions(sessionSettings);
            if (sessionSettings == null || string.IsNullOrWhiteSpace(sessionSettings.selectedEventId)) { return 0; }

            int index = options.IndexOf(sessionSettings.selectedEventId);
            return index < 0 ? 0 : index;
        }

        private static int GetVariablePopupIndex(DAV_SessionVisualisationSettings sessionSettings)
        {
            List<string> options = BuildVariableOptions(sessionSettings);
            if (sessionSettings == null || string.IsNullOrWhiteSpace(sessionSettings.selectedVariableName)) { return 0; }

            int index = options.IndexOf(sessionSettings.selectedVariableName);
            return index < 0 ? 0 : index;
        }

        private static DAV_EventDefinition GetSelectedEventDefinition(DAV_SessionVisualisationSettings sessionSettings)
        {
            if (state == null || state.Settings == null || sessionSettings == null || string.IsNullOrWhiteSpace(sessionSettings.selectedEventId)) { return null; }
            return state.Settings.GetEventDefinitionById(sessionSettings.selectedEventId);
        }

        private static Color GetDrawColor(DAV_ImportedSessionDatabase.ImportedLoggedEventData entry, DAV_SessionVisualisationSettings sessionSettings)
        {
            if (entry == null || state == null || state.Settings == null || sessionSettings == null) { return Color.white; }

            DAV_EventDefinition def = state.Settings.GetEventDefinitionById(entry.eventId);
            if (def == null) { return Color.white; }

            if (sessionSettings.colourMode == DAV_VisualisationState.DAV_ColourMode.EventColour) { return def.VisualisationColor; }
            if (string.IsNullOrWhiteSpace(sessionSettings.selectedVariableName)) { return def.VisualisationColor; }

            DAV_EventVarDefinition varDef = def.GetVariableDefinition(sessionSettings.selectedVariableName);
            if (varDef == null || entry.variables == null) { return def.VisualisationColor; }

            for (int i = 0; i < entry.variables.Count; i++)
            {
                DAV_ImportedSessionDatabase.ImportedEventVar importedVar = entry.variables[i];
                if (importedVar == null || importedVar.variableName != sessionSettings.selectedVariableName) { continue; }
                return varDef.color;
            }

            return def.VisualisationColor;
        }
    }
}
#endif