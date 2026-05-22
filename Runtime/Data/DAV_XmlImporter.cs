using System;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Imports analytics session database XML into a visualisation friendly data container.
    // Converts exported XML back into plain data that the editor visualiser can filter and display.
    public static class DAV_XmlImporter
    {
        public static DAV_ImportedSessionDatabase LoadSessionDatabaseFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) { return null; }

            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(filePath);

            XmlElement root = xmlDoc["sessionDatabase"];
            if (root == null) { return null; }

            DAV_ImportedSessionDatabase database = new DAV_ImportedSessionDatabase
            {
                databaseId = GetAttribute(root, "databaseId"),
                createdAtUtc = GetAttribute(root, "createdAtUtc"),
                lastUpdatedUtc = GetAttribute(root, "lastUpdatedUtc"),
                sourceFilePath = filePath
            };

            XmlNodeList sessionNodes = root.SelectNodes("session");

            for (int s = 0; s < sessionNodes.Count; s++)
            {
                XmlElement sessionNode = sessionNodes[s] as XmlElement;
                if (sessionNode == null) { continue; }

                DAV_ImportedSessionDatabase.ImportedSessionData session = new DAV_ImportedSessionDatabase.ImportedSessionData
                {
                    sessionId = GetAttribute(sessionNode, "sessionId"),
                    createdAtUtc = GetAttribute(sessionNode, "createdAtUtc"),
                    sceneName = GetAttribute(sessionNode, "sceneName")
                };

                XmlNodeList eventNodes = sessionNode.SelectNodes("event");

                for (int e = 0; e < eventNodes.Count; e++)
                {
                    XmlElement eventNode = eventNodes[e] as XmlElement;
                    if (eventNode == null) { continue; }

                    DAV_ImportedSessionDatabase.ImportedLoggedEventData loggedEvent = new DAV_ImportedSessionDatabase.ImportedLoggedEventData
                    {
                        eventId = GetAttribute(eventNode, "eventId"),
                        eventDisplayName = GetAttribute(eventNode, "eventDisplayName"),
                        sessionId = GetAttribute(eventNode, "sessionId"),
                        timestampUtc = GetAttribute(eventNode, "timestampUtc"),
                        timeSinceSessionStart = ParseFloat(GetAttribute(eventNode, "timeSinceSessionStart")),
                        sceneName = GetAttribute(eventNode, "sceneName"),
                        objectName = GetAttribute(eventNode, "objectName"),
                        hasPosition = ParseBool(GetAttribute(eventNode, "hasPosition"))
                    };

                    XmlElement positionNode = eventNode["position"];

                    if (positionNode != null)
                    {
                        loggedEvent.worldPosition = new Vector3(
                            ParseFloat(GetAttribute(positionNode, "x")),
                            ParseFloat(GetAttribute(positionNode, "y")),
                            ParseFloat(GetAttribute(positionNode, "z"))
                        );
                    }

                    XmlElement varsNode = eventNode["variables"];

                    if (varsNode != null)
                    {
                        XmlNodeList varNodes = varsNode.SelectNodes("var");

                        for (int v = 0; v < varNodes.Count; v++)
                        {
                            XmlElement varNode = varNodes[v] as XmlElement;
                            if (varNode == null) { continue; }

                            DAV_ImportedSessionDatabase.ImportedEventVar importedVar = new DAV_ImportedSessionDatabase.ImportedEventVar
                            {
                                variableName = GetAttribute(varNode, "name")
                            };

                            // if type parse fails, fall back to string so the importer still keeps the data
                            if (!Enum.TryParse(GetAttribute(varNode, "type"), out importedVar.variableType))
                            {
                                importedVar.variableType = DAV_EventVariableType.String;
                            }

                            switch (importedVar.variableType)
                            {
                                case DAV_EventVariableType.String:
                                    importedVar.stringValue = GetAttribute(varNode, "value");
                                    break;

                                case DAV_EventVariableType.Int:
                                    importedVar.intValue = ParseInt(GetAttribute(varNode, "value"));
                                    break;

                                case DAV_EventVariableType.Float:
                                    importedVar.floatValue = ParseFloat(GetAttribute(varNode, "value"));
                                    break;

                                case DAV_EventVariableType.Bool:
                                    importedVar.boolValue = ParseBool(GetAttribute(varNode, "value"));
                                    break;

                                case DAV_EventVariableType.Vector2:
                                    importedVar.vector2Value = new Vector2(
                                        ParseFloat(GetAttribute(varNode, "x")),
                                        ParseFloat(GetAttribute(varNode, "y"))
                                    );
                                    break;

                                case DAV_EventVariableType.Vector3:
                                    importedVar.vector3Value = new Vector3(
                                        ParseFloat(GetAttribute(varNode, "x")),
                                        ParseFloat(GetAttribute(varNode, "y")),
                                        ParseFloat(GetAttribute(varNode, "z"))
                                    );
                                    break;
                            }

                            loggedEvent.variables.Add(importedVar);
                        }
                    }

                    session.loggedEvents.Add(loggedEvent);
                }

                database.sessions.Add(session);
            }

            return database;
        }

        private static string GetAttribute(XmlElement element, string attributeName)
        {
            if (element == null || !element.HasAttribute(attributeName)) { return string.Empty; }
            return element.GetAttribute(attributeName);
        }

        private static float ParseFloat(string value)
        {
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result)) { return result; }
            return 0f;
        }

        private static int ParseInt(string value)
        {
            if (int.TryParse(value, out int result)) { return result; }
            return 0;
        }

        private static bool ParseBool(string value)
        {
            if (bool.TryParse(value, out bool result)) { return result; }
            return false;
        }
    }
}