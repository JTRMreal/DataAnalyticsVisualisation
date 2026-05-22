using System.Collections.Generic;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds all settings for the tool and the list of valid event definitions.
    // ScriptableObject asset assigned to DAV_DataAnalyticsEventLogger.
    [CreateAssetMenu(fileName = "DAV_Settings", menuName = "Data Analytics Visualisation/Settings")]
    public class DAV_Settings : ScriptableObject
    {
        [Header("Event Definitions")]
        [SerializeField] private List<DAV_EventDefinition> eventDefinitions = new List<DAV_EventDefinition>();

        [Header("Session Settings")]
        [SerializeField] private string sessionPrefix = "DAV_Session";
        [SerializeField] private bool autoStartSessionOnAwake = true;
        [SerializeField] private bool persistBetweenScenes = true;

        [Header("Export Settings")]
        [SerializeField] private string editorSessionExportFolder = "Assets/DataAnalyticsVisualisation/SessionDatabaseExports";

        [Header("Debug")]
        [SerializeField] private bool logAnalytics;

        public IReadOnlyList<DAV_EventDefinition> EventDefinitions => eventDefinitions;
        public string SessionPrefix => sessionPrefix;
        public bool AutoStartSessionOnAwake => autoStartSessionOnAwake;
        public bool PersistBetweenScenes => persistBetweenScenes;
        public string EditorSessionExportFolder => editorSessionExportFolder;
        public bool LogAnalytics => logAnalytics;

        public DAV_EventDefinition GetEventDefinitionById(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId)) { return null; }

            for (int i = 0; i < eventDefinitions.Count; i++)
            {
                DAV_EventDefinition def = eventDefinitions[i];
                if (def == null || string.IsNullOrWhiteSpace(def.EventId)) { continue; }
                if (def.EventId == eventId) { return def; }
            }

            return null;
        }

        public bool HasEventDefinition(string eventId)
        {
            return GetEventDefinitionById(eventId) != null;
        }
    }
}