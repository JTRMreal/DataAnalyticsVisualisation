using System.Collections.Generic;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Builds filtered point cloud data from an imported session database.
    // Converts imported events into VFX-ready points based on the currently selected filters and colour mode.
    public static class DAV_PointCloudBuilder
    {
        public static List<DAV_VisualisationPoint> BuildPoints(DAV_ImportedSessionDatabase database, DAV_Settings settings, int selectedSessionIndex, string selectedEventId, DAV_VisualisationState.DAV_ColourMode colourMode, string selectedVariableName, float pointSize = 0.1f, float intensity = 1f)
        {
            List<DAV_VisualisationPoint> points = new List<DAV_VisualisationPoint>();

            if (database == null || database.sessions == null) { return points; }

            for (int s = 0; s < database.sessions.Count; s++)
            {
                if (selectedSessionIndex >= 0 && s != selectedSessionIndex) { continue; }

                DAV_ImportedSessionDatabase.ImportedSessionData session = database.sessions[s];
                if (session == null || session.loggedEvents == null) { continue; }

                float t = 0f;

                // find the latest event time in this session so lifetime colour mode can normalise across the session
                foreach (DAV_ImportedSessionDatabase.ImportedLoggedEventData e in session.loggedEvents)
                {
                    if (e == null) { continue; }
                    if (e.timeSinceSessionStart > t) { t = e.timeSinceSessionStart; }
                }

                for (int e = 0; e < session.loggedEvents.Count; e++)
                {
                    DAV_ImportedSessionDatabase.ImportedLoggedEventData entry = session.loggedEvents[e];
                    if (entry == null || !entry.hasPosition) { continue; }

                    // event filter
                    if (!string.IsNullOrWhiteSpace(selectedEventId) && entry.eventId != selectedEventId) { continue; }

                    // variable colour mode only makes sense if the selected variable actually exists on the event entry
                    if (colourMode == DAV_VisualisationState.DAV_ColourMode.VariableColour)
                    {
                        bool skip = true;

                        foreach (var v in entry.variables)
                        {
                            if (v.variableName == selectedVariableName) { skip = false; }
                        }

                        if (skip) { continue; }
                    }

                    Color drawColor = GetPointColor(entry, settings, colourMode, selectedVariableName, t);
                    points.Add(new DAV_VisualisationPoint(entry.worldPosition, drawColor, pointSize, intensity));
                }
            }

            return points;
        }

        private static Color GetPointColor(DAV_ImportedSessionDatabase.ImportedLoggedEventData entry, DAV_Settings settings, DAV_VisualisationState.DAV_ColourMode colourMode, string selectedVariableName, float endOfTimeline)
        {
            if (entry == null || settings == null) { return Color.white; }

            DAV_EventDefinition def = settings.GetEventDefinitionById(entry.eventId);
            if (def == null) { return Color.white; }

            // simple per-event colour
            if (colourMode == DAV_VisualisationState.DAV_ColourMode.EventColour) { return def.VisualisationColor; }

            // lifetime colour runs along the event definition gradient using time since session start
            if (colourMode == DAV_VisualisationState.DAV_ColourMode.LifeTimeColour)
            {
                if (endOfTimeline <= 0f) { return def.VisualisationColor; }
                return def.TimelineGradient.Evaluate(entry.timeSinceSessionStart / endOfTimeline);
            }

            // if no variable selected, just fall back to the event colour
            if (string.IsNullOrWhiteSpace(selectedVariableName)) { return def.VisualisationColor; }

            DAV_EventVarDefinition varDef = def.GetVariableDefinition(selectedVariableName);
            if (varDef == null || entry.variables == null) { return def.VisualisationColor; }

            // only use the variable colour if this event entry actually contains that variable
            for (int i = 0; i < entry.variables.Count; i++)
            {
                DAV_ImportedSessionDatabase.ImportedEventVar importedVar = entry.variables[i];
                if (importedVar == null || importedVar.variableName != selectedVariableName) { continue; }
                return varDef.color;
            }

            return def.VisualisationColor;
        }
    }
}