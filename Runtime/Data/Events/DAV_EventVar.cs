using System;
using System.Globalization;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds a runtime analytics variable passed into the logger when an event is recorded.
    // Supports a fixed set of serializable value types for XML export and later visualisation.
    [Serializable]
    public class DAV_EventVar
    {
        public string variableName;
        public DAV_EventVariableType variableType;

        public string stringValue;
        public int intValue;
        public float floatValue;
        public bool boolValue;
        public Vector2 vector2Value;
        public Vector3 vector3Value;

        public DAV_EventVar(string name, string value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.String;
            stringValue = value;
        }

        public DAV_EventVar(string name, int value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.Int;
            intValue = value;
        }

        public DAV_EventVar(string name, float value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.Float;
            floatValue = value;
        }

        public DAV_EventVar(string name, bool value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.Bool;
            boolValue = value;
        }

        public DAV_EventVar(string name, Vector2 value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.Vector2;
            vector2Value = value;
        }

        public DAV_EventVar(string name, Vector3 value)
        {
            variableName = name;
            variableType = DAV_EventVariableType.Vector3;
            vector3Value = value;
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(variableName);
        }

        public string GetValueAsString()
        {
            return variableType == DAV_EventVariableType.String ? stringValue :
                   variableType == DAV_EventVariableType.Int ? intValue.ToString() :
                   variableType == DAV_EventVariableType.Float ? floatValue.ToString(CultureInfo.InvariantCulture) :
                   variableType == DAV_EventVariableType.Bool ? boolValue.ToString() :
                   variableType == DAV_EventVariableType.Vector2 ? $"{vector2Value.x.ToString(CultureInfo.InvariantCulture)},{vector2Value.y.ToString(CultureInfo.InvariantCulture)}" :
                   variableType == DAV_EventVariableType.Vector3 ? $"{vector3Value.x.ToString(CultureInfo.InvariantCulture)},{vector3Value.y.ToString(CultureInfo.InvariantCulture)},{vector3Value.z.ToString(CultureInfo.InvariantCulture)}" :
                   string.Empty;
        }
    }
}