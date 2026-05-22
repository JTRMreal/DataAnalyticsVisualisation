using System.Collections.Generic;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds the currently loaded visualisation data and editor-side state for the scene visualiser.
    // Stores imported XML data, which session is selected, shared overlay settings, and per-session display settings.
    // This lives on the editor side only and acts like the working state object for the overlay / scene visualiser workflow.
    public class DAV_VisualisationState : ScriptableObject
    {
        public enum DAV_ColourMode
        {
            EventColour,
            VariableColour,
            LifeTimeColour
        }

        [Header("Source")]
        [SerializeField] private DAV_Settings settings;
        [SerializeField] private string xmlFilePath;
        [SerializeField] private bool showHelpBoxes = true;

        [Header("Selection")]
        [SerializeField] private int selectedSessionIndex = -1;

        [Header("Point Cloud")]
        [SerializeField] private DAV_PointCloudVisualiser pointCloudVisualiser;

        [Header("Labels")]
        [SerializeField] private float labelRevealDelay = 0.6f;
        [SerializeField] private float labelWorldDistance = 6f;
        [SerializeField] private float labelScreenRadius = 120f;

        [Header("Overlay Sections")]
        [SerializeField] private bool showSourceSection = true;
        [SerializeField] private bool showFilterSection = true;
        [SerializeField] private bool showDisplaySection = true;
        [SerializeField] private bool showInfoSection = true;

        // each imported session can keep its own visual settings instead of sharing one global set
        [SerializeField] private List<DAV_SessionVisualisationSettings> sessionSettings = new List<DAV_SessionVisualisationSettings>();

        // imported XML data currently loaded into the visualiser
        private DAV_ImportedSessionDatabase importedDatabase;

        public DAV_Settings Settings => settings;
        public string XmlFilePath { get => xmlFilePath; set => xmlFilePath = value; }
        public bool ShowHelpBoxes { get => showHelpBoxes; set => showHelpBoxes = value; }
        public int SelectedSessionIndex { get => selectedSessionIndex; set => selectedSessionIndex = value; }
        public DAV_PointCloudVisualiser PointCloudVisualiser { get => pointCloudVisualiser; set => pointCloudVisualiser = value; }
        public float LabelRevealDelay { get => labelRevealDelay; set => labelRevealDelay = value; }
        public float LabelWorldDistance { get => labelWorldDistance; set => labelWorldDistance = value; }
        public float LabelScreenRadius { get => labelScreenRadius; set => labelScreenRadius = value; }
        public bool ShowSourceSection { get => showSourceSection; set => showSourceSection = value; }
        public bool ShowFilterSection { get => showFilterSection; set => showFilterSection = value; }
        public bool ShowDisplaySection { get => showDisplaySection; set => showDisplaySection = value; }
        public bool ShowInfoSection { get => showInfoSection; set => showInfoSection = value; }
        public DAV_ImportedSessionDatabase ImportedDatabase => importedDatabase;
        public IReadOnlyList<DAV_SessionVisualisationSettings> SessionSettings => sessionSettings;

        public void SetSettings(DAV_Settings newSettings)
        {
            settings = newSettings;
        }

        public bool Reload()
        {
            // replace current imported data with a fresh load from the chosen XML file
            importedDatabase = DAV_XmlImporter.LoadSessionDatabaseFromFile(xmlFilePath);

            // make sure the per-session settings list matches the newly loaded database
            SyncSessionSettingsToImportedDatabase();

            // clamp / clear selection if the old selected session is no longer valid
            ValidateSelection();

            return importedDatabase != null;
        }

        public bool MergeImportedDataFromFile(string filePath)
        {
            DAV_ImportedSessionDatabase newDatabase = DAV_XmlImporter.LoadSessionDatabaseFromFile(filePath);
            if (newDatabase == null) { return false; }

            // merge current imported data with the new imported file
            importedDatabase = DAV_ImportedDatabaseUtility.Merge(importedDatabase, newDatabase);

            // update per-session settings so newly merged sessions get settings too
            SyncSessionSettingsToImportedDatabase();
            ValidateSelection();

            return importedDatabase != null;
        }

        public void ClearImportedData()
        {
            importedDatabase = null;
            selectedSessionIndex = -1;
            sessionSettings.Clear();
        }

        public DAV_ImportedSessionDatabase.ImportedSessionData GetSelectedSession()
        {
            if (importedDatabase == null || importedDatabase.sessions == null) { return null; }
            if (selectedSessionIndex < 0 || selectedSessionIndex >= importedDatabase.sessions.Count) { return null; }
            return importedDatabase.sessions[selectedSessionIndex];
        }

        public DAV_SessionVisualisationSettings GetSelectedSessionSettings()
        {
            DAV_ImportedSessionDatabase.ImportedSessionData session = GetSelectedSession();
            if (session == null) { return null; }
            return GetOrCreateSessionSettings(session.sessionId);
        }

        public DAV_SessionVisualisationSettings GetOrCreateSessionSettings(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId)) { return null; }

            for (int i = 0; i < sessionSettings.Count; i++)
            {
                DAV_SessionVisualisationSettings existingSettings = sessionSettings[i];
                if (existingSettings == null || existingSettings.sessionId != sessionId) { continue; }
                return existingSettings;
            }

            // create default visual settings for a session the first time it is seen
            DAV_SessionVisualisationSettings newSettings = new DAV_SessionVisualisationSettings
            {
                sessionId = sessionId
            };

            sessionSettings.Add(newSettings);
            return newSettings;
        }

        public void ValidateSelection()
        {
            if (importedDatabase == null || importedDatabase.sessions == null || importedDatabase.sessions.Count == 0)
            {
                selectedSessionIndex = -1;
                return;
            }

            // clamp to last valid session if the index is now too high after reload / merge
            if (selectedSessionIndex >= importedDatabase.sessions.Count)
            {
                selectedSessionIndex = importedDatabase.sessions.Count - 1;
            }

            if (selectedSessionIndex < -1)
            {
                selectedSessionIndex = -1;
            }

            DAV_SessionVisualisationSettings selectedSettings = GetSelectedSessionSettings();
            if (selectedSettings == null) { return; }

            // clear invalid event / variable selections if the selected session no longer supports them
            if (!IsEventIdValidForSelectedSession(selectedSettings.selectedEventId))
            {
                selectedSettings.selectedEventId = string.Empty;
            }

            if (!IsVariableNameValidForSelectedSession(selectedSettings.selectedEventId, selectedSettings.selectedVariableName))
            {
                selectedSettings.selectedVariableName = string.Empty;
            }
        }

        private void SyncSessionSettingsToImportedDatabase()
        {
            if (importedDatabase == null || importedDatabase.sessions == null)
            {
                sessionSettings.Clear();
                return;
            }

            // remove any stored settings whose session no longer exists in the imported database
            for (int i = sessionSettings.Count - 1; i >= 0; i--)
            {
                DAV_SessionVisualisationSettings existingSettings = sessionSettings[i];
                if (existingSettings == null)
                {
                    sessionSettings.RemoveAt(i);
                    continue;
                }

                bool found = false;

                for (int s = 0; s < importedDatabase.sessions.Count; s++)
                {
                    DAV_ImportedSessionDatabase.ImportedSessionData session = importedDatabase.sessions[s];
                    if (session == null || session.sessionId != existingSettings.sessionId) { continue; }
                    found = true;
                    break;
                }

                if (!found)
                {
                    sessionSettings.RemoveAt(i);
                }
            }

            // create settings for any imported sessions that do not have them yet
            for (int s = 0; s < importedDatabase.sessions.Count; s++)
            {
                DAV_ImportedSessionDatabase.ImportedSessionData session = importedDatabase.sessions[s];
                if (session == null || string.IsNullOrWhiteSpace(session.sessionId)) { continue; }
                GetOrCreateSessionSettings(session.sessionId);
            }
        }

        private bool IsEventIdValidForSelectedSession(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId)) { return true; }

            DAV_ImportedSessionDatabase.ImportedSessionData session = GetSelectedSession();
            if (session == null || session.loggedEvents == null) { return false; }

            for (int i = 0; i < session.loggedEvents.Count; i++)
            {
                DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = session.loggedEvents[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.eventId)) { continue; }
                if (entry.eventId == eventId) { return true; }
            }

            return false;
        }

        private bool IsVariableNameValidForSelectedSession(string eventId, string variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName)) { return true; }
            if (string.IsNullOrWhiteSpace(eventId)) { return false; }
            if (settings == null) { return false; }

            DAV_EventDefinition definition = settings.GetEventDefinitionById(eventId);
            if (definition == null) { return false; }

            DAV_EventVarDefinition varDefinition = definition.GetVariableDefinition(variableName);
            return varDefinition != null;
        }
    }
}