using System.Collections.Generic;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Defines a single analytics event type.
    // Lives as a ScriptableObject asset and is referenced by DAV_Settings.
    // Used to keep event names, capture options, and expected variables consistent.
    [CreateAssetMenu(fileName = "DAV_EventDefinition", menuName = "Data Analytics Visualisation/Event Definition")]
    public class DAV_EventDefinition : ScriptableObject
    {
        [Header("Event Info")]
        [SerializeField] private string eventId = "event_id";
        [SerializeField] private string displayName = "New Event";
        [SerializeField][TextArea(2, 4)] private string description;

        [Header("Captured Data")]
        [SerializeField] private bool capturePosition = true;
        [SerializeField] private bool captureObjectName = true;

        [Header("Visualisation")]
        [SerializeField] private Color visualisationColor = Color.white;
        [SerializeField] private Gradient timelineGradient = new Gradient();

        [Header("Event Variables")]
        [SerializeField] private List<DAV_EventVarDefinition> variables = new List<DAV_EventVarDefinition>();

        public string EventId => eventId;
        public string DisplayName => displayName;
        public string Description => description;

        public bool CapturePosition => capturePosition;
        public bool CaptureObjectName => captureObjectName;
        public Color VisualisationColor => visualisationColor;
        public Gradient TimelineGradient => timelineGradient;

        public IReadOnlyList<DAV_EventVarDefinition> Variables => variables;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(eventId);
        }

        public DAV_EventVarDefinition GetVariableDefinition(string variableName)
        {
            if (string.IsNullOrWhiteSpace(variableName)) { return null; }

            for (int i = 0; i < variables.Count; i++)
            {
                DAV_EventVarDefinition variable = variables[i];
                if (variable == null || !variable.IsValid()) { continue; }
                if (variable.variableName == variableName) { return variable; }
            }

            return null;
        }

        public bool HasVariableDefinition(string variableName, DAV_EventVariableType variableType)
        {
            DAV_EventVarDefinition definition = GetVariableDefinition(variableName);
            if (definition == null) { return false; }
            return definition.variableType == variableType;
        }
    }
}