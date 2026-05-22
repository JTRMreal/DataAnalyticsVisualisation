using System;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds display settings for a single imported session.
    // Allows different sessions in the same imported database to use different visualisation settings.
    [Serializable]
    public class DAV_SessionVisualisationSettings
    {
        public string sessionId;
        public bool enabled = true;
        public string selectedEventId;
        public string selectedVariableName;
        public DAV_VisualisationState.DAV_ColourMode colourMode = DAV_VisualisationState.DAV_ColourMode.EventColour;
        public float pointSize = 0.1f;
        public float pointIntensity = 1f;
        public bool drawLabels = true;
    }
}