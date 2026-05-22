using System.Globalization;
using System.IO;
using System.Xml;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Handles manual XML export for analytics data.
    // Writes one XML file for the whole session database.
    // The XML is written manually so only the active value for each event variable is stored.
    public static class DAV_XmlUtility
    {
        public static string BuildSessionDatabaseXml(DAV_SessionDatabase database)
        {
            if (database == null) { return string.Empty; }

            XmlDocument xmlDoc = new XmlDocument();

            XmlElement root = xmlDoc.CreateElement("sessionDatabase");
            root.SetAttribute("databaseId", database.databaseId ?? string.Empty);
            root.SetAttribute("createdAtUtc", database.createdAtUtc ?? string.Empty);
            root.SetAttribute("lastUpdatedUtc", database.lastUpdatedUtc ?? string.Empty);
            xmlDoc.AppendChild(root);

            if (database.sessions != null)
            {
                for (int i = 0; i < database.sessions.Count; i++)
                {
                    DAV_SessionData session = database.sessions[i];
                    if (session == null) { continue; }

                    XmlElement sessionNode = xmlDoc.CreateElement("session");
                    sessionNode.SetAttribute("sessionId", session.sessionId ?? string.Empty);
                    sessionNode.SetAttribute("createdAtUtc", session.createdAtUtc ?? string.Empty);
                    sessionNode.SetAttribute("sceneName", session.sceneName ?? string.Empty);
                    root.AppendChild(sessionNode);

                    if (session.loggedEvents == null) { continue; }

                    for (int e = 0; e < session.loggedEvents.Count; e++)
                    {
                        DAV_SessionData.LoggedEventData loggedEvent = session.loggedEvents[e];
                        if (loggedEvent == null) { continue; }

                        XmlElement eventNode = xmlDoc.CreateElement("event");
                        eventNode.SetAttribute("eventId", loggedEvent.eventId ?? string.Empty);
                        eventNode.SetAttribute("eventDisplayName", loggedEvent.eventDisplayName ?? string.Empty);
                        eventNode.SetAttribute("sessionId", loggedEvent.sessionId ?? string.Empty);
                        eventNode.SetAttribute("timestampUtc", loggedEvent.timestampUtc ?? string.Empty);
                        eventNode.SetAttribute("timeSinceSessionStart", loggedEvent.timeSinceSessionStart.ToString(CultureInfo.InvariantCulture));
                        eventNode.SetAttribute("sceneName", loggedEvent.sceneName ?? string.Empty);
                        eventNode.SetAttribute("objectName", loggedEvent.objectName ?? string.Empty);
                        eventNode.SetAttribute("hasPosition", loggedEvent.hasPosition.ToString());
                        sessionNode.AppendChild(eventNode);

                        // position is only written if the event definition said this event captures position
                        if (loggedEvent.hasPosition)
                        {
                            XmlElement posNode = xmlDoc.CreateElement("position");
                            posNode.SetAttribute("x", loggedEvent.worldPosition.x.ToString(CultureInfo.InvariantCulture));
                            posNode.SetAttribute("y", loggedEvent.worldPosition.y.ToString(CultureInfo.InvariantCulture));
                            posNode.SetAttribute("z", loggedEvent.worldPosition.z.ToString(CultureInfo.InvariantCulture));
                            eventNode.AppendChild(posNode);
                        }

                        if (loggedEvent.variables == null || loggedEvent.variables.Count == 0) { continue; }

                        XmlElement varsNode = xmlDoc.CreateElement("variables");
                        eventNode.AppendChild(varsNode);

                        for (int v = 0; v < loggedEvent.variables.Count; v++)
                        {
                            DAV_EventVar varData = loggedEvent.variables[v];
                            if (varData == null || !varData.IsValid()) { continue; }

                            XmlElement varNode = xmlDoc.CreateElement("var");
                            varNode.SetAttribute("name", varData.variableName ?? string.Empty);
                            varNode.SetAttribute("type", varData.variableType.ToString());
                            varsNode.AppendChild(varNode);

                            // only write the value fields that matter for the current variable type
                            switch (varData.variableType)
                            {
                                case DAV_EventVariableType.String:
                                    varNode.SetAttribute("value", varData.stringValue ?? string.Empty);
                                    break;

                                case DAV_EventVariableType.Int:
                                    varNode.SetAttribute("value", varData.intValue.ToString());
                                    break;

                                case DAV_EventVariableType.Float:
                                    varNode.SetAttribute("value", varData.floatValue.ToString(CultureInfo.InvariantCulture));
                                    break;

                                case DAV_EventVariableType.Bool:
                                    varNode.SetAttribute("value", varData.boolValue.ToString());
                                    break;

                                case DAV_EventVariableType.Vector2:
                                    varNode.SetAttribute("x", varData.vector2Value.x.ToString(CultureInfo.InvariantCulture));
                                    varNode.SetAttribute("y", varData.vector2Value.y.ToString(CultureInfo.InvariantCulture));
                                    break;

                                case DAV_EventVariableType.Vector3:
                                    varNode.SetAttribute("x", varData.vector3Value.x.ToString(CultureInfo.InvariantCulture));
                                    varNode.SetAttribute("y", varData.vector3Value.y.ToString(CultureInfo.InvariantCulture));
                                    varNode.SetAttribute("z", varData.vector3Value.z.ToString(CultureInfo.InvariantCulture));
                                    break;
                            }
                        }
                    }
                }
            }

            using (StringWriter stringWriter = new StringWriter())
            using (XmlTextWriter xmlWriter = new XmlTextWriter(stringWriter) { Formatting = Formatting.Indented })
            {
                xmlDoc.WriteTo(xmlWriter);
                xmlWriter.Flush();
                return stringWriter.ToString();
            }
        }

        public static void SaveSessionDatabaseXml(string xml, string filePath)
        {
            if (string.IsNullOrWhiteSpace(xml) || string.IsNullOrWhiteSpace(filePath)) { return; }

            string directory = Path.GetDirectoryName(filePath);

            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(filePath, xml);
        }
    }
}