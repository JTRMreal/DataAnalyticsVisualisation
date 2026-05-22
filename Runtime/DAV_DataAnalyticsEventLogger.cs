using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Main runtime analytics logger.
    // Lives once in scene and is called globally through Instance.
    // Responsible for creating sessions, validating logged events, storing them in memory, and exporting the session database.
    public class DAV_DataAnalyticsEventLogger : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private DAV_Settings settings;

        [Header("Runtime Data")]
        [SerializeField] private DAV_SessionDatabase sessionDatabase = new DAV_SessionDatabase();

        private static DAV_DataAnalyticsEventLogger instance;

        // current active session being written to
        private DAV_SessionData currentSession;

        // used to calculate timeSinceSessionStart on each logged event
        private float sessionStartTime;

        public static DAV_DataAnalyticsEventLogger Instance => instance;

        public DAV_Settings Settings => settings;
        public DAV_SessionDatabase SessionDatabase => sessionDatabase;
        public DAV_SessionData CurrentSession => currentSession;
        public bool HasActiveSession => currentSession != null;

        private void Awake()
        {
            // only allow one global logger
            if (instance != null && instance != this)
            {
                Debug.LogWarning("Duplicate DAV_DataAnalyticsEventLogger found. Destroying new instance.", this);
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (sessionDatabase == null) { sessionDatabase = new DAV_SessionDatabase(); }

            // persistence because the logger will need to survive scene changes to keep session
            if (settings != null && settings.PersistBetweenScenes) { DontDestroyOnLoad(gameObject); }

            // optional automatic session start for convenience
            if (settings != null && settings.AutoStartSessionOnAwake) { StartNewSession(); }
        }

        public void StartNewSession()
        {
            string sessionId = BuildSessionId();
            string createdAtUtc = DateTime.UtcNow.ToString("o");
            string sceneName = SceneManager.GetActiveScene().name;

            currentSession = new DAV_SessionData(sessionId, createdAtUtc, sceneName);
            sessionDatabase.AddSession(currentSession);
            sessionStartTime = Time.time;

            if (settings != null && settings.LogAnalytics)
            {
                Debug.Log($"Started analytics session: {sessionId}", this);
            }
        }

        public void EndCurrentSession()
        {
            if (currentSession == null) { return; }

            if (settings != null && settings.LogAnalytics)
            {
                Debug.Log($"Ended analytics session: {currentSession.sessionId}. Event count: {currentSession.GetEventCount()}", this);
            }

            // session stays inside the database, this just stops new events being written to it
            currentSession = null;
            sessionDatabase.Touch();
        }

        public void ClearAllSessions()
        {
            sessionDatabase.ClearSessions();
            currentSession = null;

            if (settings != null && settings.LogAnalytics)
            {
                Debug.Log("Cleared all analytics sessions.", this);
            }
        }

        public string ExportSessionDatabaseToXml(bool logToConsole = true, bool saveToFile = true)
        {
            if (sessionDatabase == null)
            {
                Debug.LogWarning("DAV_DataAnalyticsEventLogger could not export database because it is null.", this);
                return string.Empty;
            }

            // touch before export so the database update timestamp is current
            sessionDatabase.Touch();

            string xml = DAV_XmlUtility.BuildSessionDatabaseXml(sessionDatabase);

            if (logToConsole)
            {
                Debug.Log($"DAV Session Database Export:\n{xml}", this);
            }

            if (saveToFile)
            {
                SaveXmlToFile(xml, BuildDatabaseFileName());
            }

            return xml;
        }

        public string ExportAndEndCurrentSessionToDatabaseXml(bool logToConsole = true, bool saveToFile = true)
        {
            if (currentSession != null)
            {
                if (settings != null && settings.LogAnalytics)
                {
                    Debug.Log($"Ending active session before database export: {currentSession.sessionId}", this);
                }

                currentSession = null;
            }

            return ExportSessionDatabaseToXml(logToConsole, saveToFile);
        }

        public void LogEvent(string eventId, DateTime timestampUtc, Vector3 worldPosition, params DAV_EventVar[] variables)
        {
            LogEvent(eventId, timestampUtc, worldPosition, null, variables);
        }

        public void LogEvent(string eventId, DateTime timestampUtc, Vector3 worldPosition, GameObject sourceObject, params DAV_EventVar[] variables)
        {
            if (settings == null)
            {
                Debug.LogWarning("DAV_DataAnalyticsEventLogger could not resolve eventId because settings are missing.", this);
                return;
            }

            // event ids are resolved through settings so only valid configured events can be logged
            DAV_EventDefinition eventDefinition = settings.GetEventDefinitionById(eventId);
            if (eventDefinition == null)
            {
                Debug.LogWarning($"DAV_DataAnalyticsEventLogger could not find event definition with id: {eventId}", this);
                return;
            }

            LogEvent(eventDefinition, timestampUtc, worldPosition, sourceObject, variables);
        }

        public void LogEvent(DAV_EventDefinition eventDefinition, DateTime timestampUtc, Vector3 worldPosition, params DAV_EventVar[] variables)
        {
            LogEvent(eventDefinition, timestampUtc, worldPosition, null, variables);
        }

        public void LogEvent(DAV_EventDefinition eventDefinition, DateTime timestampUtc, Vector3 worldPosition, GameObject sourceObject, params DAV_EventVar[] variables)
        {
            if (eventDefinition == null)
            {
                Debug.LogWarning("DAV_DataAnalyticsEventLogger could not log event because eventDefinition was null.", this);
                return;
            }

            if (!eventDefinition.IsValid())
            {
                Debug.LogWarning($"DAV_DataAnalyticsEventLogger refused to log invalid event definition: {eventDefinition.name}", this);
                return;
            }

            // if something logs before a session exists, automatically create one
            if (currentSession == null) { StartNewSession(); }
            if (currentSession == null) { return; }

            // validate runtime vars against the event definition before storing them
            List<DAV_EventVar> validatedVariables = BuildValidatedVariables(eventDefinition, variables);

            DAV_SessionData.LoggedEventData entry = new DAV_SessionData.LoggedEventData
            {
                eventId = eventDefinition.EventId,
                eventDisplayName = eventDefinition.DisplayName,
                sessionId = currentSession.sessionId,
                timestampUtc = timestampUtc.ToUniversalTime().ToString("o"),
                timeSinceSessionStart = Time.time - sessionStartTime,
                sceneName = SceneManager.GetActiveScene().name,
                hasPosition = eventDefinition.CapturePosition,
                worldPosition = eventDefinition.CapturePosition ? worldPosition : Vector3.zero,
                objectName = eventDefinition.CaptureObjectName && sourceObject != null ? sourceObject.name : string.Empty,
                variables = validatedVariables
            };

            currentSession.AddEvent(entry);
            sessionDatabase.Touch();

            if (settings != null && settings.LogAnalytics)
            {
                Debug.Log($"Logged event [{entry.eventId}] in session [{entry.sessionId}] at [{entry.timeSinceSessionStart:F2}] seconds with [{entry.variables.Count}] vars.", this);
            }
        }

        // convenience wrappers that use current utc time automatically
        public void LogEventNow(string eventId, Vector3 worldPosition, params DAV_EventVar[] variables)
        {
            LogEvent(eventId, DateTime.UtcNow, worldPosition, null, variables);
        }

        public void LogEventNow(string eventId, Vector3 worldPosition, GameObject sourceObject, params DAV_EventVar[] variables)
        {
            LogEvent(eventId, DateTime.UtcNow, worldPosition, sourceObject, variables);
        }

        public void LogEventNow(DAV_EventDefinition eventDefinition, Vector3 worldPosition, params DAV_EventVar[] variables)
        {
            LogEvent(eventDefinition, DateTime.UtcNow, worldPosition, null, variables);
        }

        public void LogEventNow(DAV_EventDefinition eventDefinition, Vector3 worldPosition, GameObject sourceObject, params DAV_EventVar[] variables)
        {
            LogEvent(eventDefinition, DateTime.UtcNow, worldPosition, sourceObject, variables);
        }

        private List<DAV_EventVar> BuildValidatedVariables(DAV_EventDefinition eventDefinition, DAV_EventVar[] variables)
        {
            List<DAV_EventVar> output = new List<DAV_EventVar>();

            if (variables != null)
            {
                for (int i = 0; i < variables.Length; i++)
                {
                    DAV_EventVar variable = variables[i];
                    if (variable == null || !variable.IsValid()) { continue; }

                    DAV_EventVarDefinition definition = eventDefinition.GetVariableDefinition(variable.variableName);

                    // skip vars that are not defined on this event
                    if (definition == null)
                    {
                        Debug.LogWarning($"DAV_DataAnalyticsEventLogger received undefined variable [{variable.variableName}] for event [{eventDefinition.EventId}].", this);
                        continue;
                    }

                    // skip vars that exist but have the wrong type
                    if (definition.variableType != variable.variableType)
                    {
                        Debug.LogWarning($"DAV_DataAnalyticsEventLogger received wrong variable type for [{variable.variableName}] on event [{eventDefinition.EventId}]. Expected [{definition.variableType}] but got [{variable.variableType}].", this);
                        continue;
                    }

                    output.Add(variable);
                }
            }

            IReadOnlyList<DAV_EventVarDefinition> definitions = eventDefinition.Variables;

            // warn if any required variables were not supplied
            for (int i = 0; i < definitions.Count; i++)
            {
                DAV_EventVarDefinition definition = definitions[i];
                if (definition == null || !definition.required) { continue; }

                bool found = false;

                for (int v = 0; v < output.Count; v++)
                {
                    if (output[v] == null || output[v].variableName != definition.variableName) { continue; }
                    found = true;
                    break;
                }

                if (!found)
                {
                    Debug.LogWarning($"DAV_DataAnalyticsEventLogger missing required variable [{definition.variableName}] for event [{eventDefinition.EventId}].", this);
                }
            }

            return output;
        }

        private void SaveXmlToFile(string xml, string fileNameWithoutExtension)
        {
            if (string.IsNullOrWhiteSpace(xml) || string.IsNullOrWhiteSpace(fileNameWithoutExtension)) { return; }

            string folderPath = GetSessionExportFolderPath();

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string filePath = Path.Combine(folderPath, $"{fileNameWithoutExtension}.xml");
            DAV_XmlUtility.SaveSessionDatabaseXml(xml, filePath);

#if UNITY_EDITOR
            AssetDatabase.Refresh();
#endif

            Debug.Log($"DAV session database XML saved to: {filePath}", this);
        }

        private string GetSessionExportFolderPath()
        {
#if UNITY_EDITOR
            if (settings != null && !string.IsNullOrWhiteSpace(settings.EditorSessionExportFolder)) { return settings.EditorSessionExportFolder; }
            return "Assets/DataAnalyticsVisualisation/SessionExports";
#else
            return Path.Combine(Application.persistentDataPath, "DAV_Sessions");
#endif
        }

        private string BuildDatabaseFileName()
        {
            string prefix = settings != null && !string.IsNullOrWhiteSpace(settings.SessionPrefix) ? settings.SessionPrefix : "DAV_SessionDatabase";
            string dbId = sessionDatabase != null && !string.IsNullOrWhiteSpace(sessionDatabase.databaseId) ? sessionDatabase.databaseId : Guid.NewGuid().ToString("N");
            return $"{prefix}_Database_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{dbId[..8]}";
        }

        private string BuildSessionId()
        {
            string prefix = settings != null && !string.IsNullOrWhiteSpace(settings.SessionPrefix) ? settings.SessionPrefix : "DAV_Session";
            return $"{prefix}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..8]}";
        }
    }
}