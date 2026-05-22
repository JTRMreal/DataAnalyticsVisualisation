using System;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Defines a variable that an event type is allowed to carry.
    // Lives inside DAV_EventDefinition as part of the expected event schema.
    [Serializable]
    public class DAV_EventVarDefinition
    {
        public string variableName;
        public DAV_EventVariableType variableType = DAV_EventVariableType.String;
        public bool required = true;
        public Color color = Color.white;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(variableName);
        }
    }

    // Summary: Defines the supported analytics variable types.
    public enum DAV_EventVariableType
    {
        String,
        Int,
        Float,
        Bool,
        Vector2,
        Vector3
    }
}