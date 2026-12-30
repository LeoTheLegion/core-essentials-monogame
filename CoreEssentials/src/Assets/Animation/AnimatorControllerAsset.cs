using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;


/// <summary>
/// An XML asset holding an animator controller: parameters, states backed by
/// <see cref="AnimationClipAsset"/>s, and transitions between states. Loaded through the
/// <see cref="AssetManager"/> like other XML assets, e.g. "Animations/character.xml".
/// Consumed by <c>AnimatorComponent</c> via its <c>ControllerAsset</c> property.
/// </summary>
public class AnimatorControllerAsset : Asset
{
    private const string XmlNamespace = "https://schemas.coreessentials.monogame/2025/animatorcontroller";
    private const string LegacyXmlNamespace = "http://schemas.coreessentials.monogame/2025/animatorcontroller";

    private readonly Dictionary<string, AnimatorParameter> _parameters = new();
    private readonly List<AnimatorState> _states = new();
    private readonly List<AnimatorTransition> _transitions = new();

    /// <summary>Gets the parameters by name, in declaration order.</summary>
    public IReadOnlyDictionary<string, AnimatorParameter> Parameters => _parameters;

    /// <summary>Gets the states, in declaration order.</summary>
    public IReadOnlyList<AnimatorState> States => _states;

    /// <summary>Gets the transitions, in declaration order.</summary>
    public IReadOnlyList<AnimatorTransition> Transitions => _transitions;

    /// <summary>
    /// Gets the name of the default state: the first state with
    /// <see cref="AnimatorState.IsDefault"/> set, otherwise the first declared state,
    /// or null when the controller declares no states.
    /// </summary>
    public string? DefaultStateName
    {
        get
        {
            foreach (var state in _states)
            {
                if (state.IsDefault)
                    return state.Name;
            }
            return _states.Count > 0 ? _states[0].Name : null;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorControllerAsset"/> class
    /// for lazy XML loading. Required as a one-argument constructor:
    /// <c>AssetManager.LoadAsset</c> instantiates assets with
    /// <c>Activator.CreateInstance(type, assetName)</c>, which only matches
    /// an exact single-argument constructor.
    /// </summary>
    /// <param name="name">The name of the XML asset to load.</param>
    public AnimatorControllerAsset(string name)
        : this(name, null, null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorControllerAsset"/> class,
    /// populated from already-built model objects (used by code-built controllers).
    /// </summary>
    /// <param name="name">The name of the XML asset to load.</param>
    /// <param name="parameters">The controller parameters, in declaration order.</param>
    /// <param name="states">The controller states, in declaration order.</param>
    /// <param name="transitions">The controller transitions, in declaration order.</param>
    public AnimatorControllerAsset(
        string name,
        IEnumerable<AnimatorParameter>? parameters = null,
        IEnumerable<AnimatorState>? states = null,
        IEnumerable<AnimatorTransition>? transitions = null)
        : base(name)
    {
        Initialize(parameters, states, transitions);
    }

    /// <summary>
    /// Loads the controller from its XML file. The file must use the
    /// <c>AnimatorControllerData</c> root element.
    /// </summary>
    /// <param name="contentManager">The content manager used to read the XML file.</param>
    public override void Load(IContentManager contentManager)
    {
        if (contentManager == null)
            throw new ArgumentNullException(nameof(contentManager));

        if (!Path.GetExtension(Name).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported animator controller format: {Path.GetExtension(Name)}. Use .xml format");

        var xml = AssetManager.LoadAsset<XMLAsset>(Name);
        if (xml == null)
            throw new ArgumentNullException(nameof(Name), "XML data cannot be null.");
        if (xml.XMLContent == null)
            throw new InvalidOperationException("XML content is missing.");

        AnimatorControllerDataXml? data;
        try
        {
            data = SafeXml.DeserializeWithNamespaces(typeof(AnimatorControllerDataXml), xml.XMLContent,
                XmlNamespace, LegacyXmlNamespace) as AnimatorControllerDataXml
                ?? throw new InvalidOperationException("Failed to deserialize animator controller metadata.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to deserialize XML animator controller metadata: {ex.Message}", ex);
        }

        var parameters = new List<AnimatorParameter>();
        if (data.Parameters != null)
        {
            foreach (var parameterXml in data.Parameters)
            {
                parameters.Add(ParseParameter(parameterXml));
            }
        }

        var states = new List<AnimatorState>();
        if (data.States != null)
        {
            foreach (var stateXml in data.States)
            {
                states.Add(new AnimatorState(
                    stateXml.Name ?? string.Empty,
                    stateXml.Clip ?? string.Empty,
                    stateXml.Looping,
                    stateXml.Speed,
                    stateXml.IsDefault ?? false));
            }
        }

        var transitions = new List<AnimatorTransition>();
        if (data.Transitions != null)
        {
            foreach (var transitionXml in data.Transitions)
            {
                var conditions = new List<AnimatorCondition>();
                if (transitionXml.Conditions != null)
                {
                    foreach (var conditionXml in transitionXml.Conditions)
                    {
                        conditions.Add(new AnimatorCondition(
                            conditionXml.Parameter ?? string.Empty,
                            ParseOperator(conditionXml.Operator),
                            conditionXml.Value ?? string.Empty));
                    }
                }
                transitions.Add(new AnimatorTransition(
                    transitionXml.From ?? string.Empty,
                    transitionXml.To ?? string.Empty,
                    conditions,
                    transitionXml.HasExitTime ?? false,
                    transitionXml.ExitTime ?? 0.9f,
                    transitionXml.Duration ?? 0f));
            }
        }

        Initialize(parameters, states, transitions);
    }

    /// <summary>Unloads the controller. No GPU resources are held.</summary>
    /// <param name="contentManager">Unused.</param>
    public override void Unload(IContentManager contentManager)
    {
        _parameters.Clear();
        _states.Clear();
        _transitions.Clear();
    }

    private void Initialize(
        IEnumerable<AnimatorParameter>? parameters,
        IEnumerable<AnimatorState>? states,
        IEnumerable<AnimatorTransition>? transitions)
    {
        _parameters.Clear();
        _states.Clear();
        _transitions.Clear();

        if (parameters != null)
        {
            foreach (var parameter in parameters)
            {
                if (parameter == null)
                    throw new ArgumentNullException(nameof(parameters), "Controller parameters cannot contain null entries.");
                if (_parameters.ContainsKey(parameter.Name))
                    throw new InvalidOperationException($"Duplicate animator parameter name '{parameter.Name}' in controller '{Name}'.");
                _parameters.Add(parameter.Name, parameter);
            }
        }

        if (states != null)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var state in states)
            {
                if (state == null)
                    throw new ArgumentNullException(nameof(states), "Controller states cannot contain null entries.");
                if (!seen.Add(state.Name))
                    throw new InvalidOperationException($"Duplicate animator state name '{state.Name}' in controller '{Name}'.");
                _states.Add(state);
            }
        }

        if (transitions != null)
        {
            foreach (var transition in transitions)
            {
                if (transition == null)
                    throw new ArgumentNullException(nameof(transitions), "Controller transitions cannot contain null entries.");
                _transitions.Add(transition);
            }
        }
    }

    private static AnimatorParameter ParseParameter(AnimatorControllerDataXml.ParameterXml parameterXml)
    {
        var type = ParseParameterType(parameterXml.Type);
        var defaultValue = parameterXml.DefaultValue ?? string.Empty;
        switch (type)
        {
            case AnimatorParameterType.Bool:
                if (string.IsNullOrWhiteSpace(defaultValue))
                    return new AnimatorParameter(parameterXml.Name ?? string.Empty, type);
                if (!bool.TryParse(defaultValue.Trim(), out var boolDefault))
                    throw new InvalidOperationException($"Invalid bool default value '{defaultValue}' for animator parameter '{parameterXml.Name}'.");
                return new AnimatorParameter(parameterXml.Name ?? string.Empty, type, boolValue: boolDefault);
            case AnimatorParameterType.Int:
                if (string.IsNullOrWhiteSpace(defaultValue))
                    return new AnimatorParameter(parameterXml.Name ?? string.Empty, type);
                if (!int.TryParse(defaultValue.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var intDefault))
                    throw new InvalidOperationException($"Invalid int default value '{defaultValue}' for animator parameter '{parameterXml.Name}'.");
                return new AnimatorParameter(parameterXml.Name ?? string.Empty, type, intValue: intDefault);
            case AnimatorParameterType.Float:
                if (string.IsNullOrWhiteSpace(defaultValue))
                    return new AnimatorParameter(parameterXml.Name ?? string.Empty, type);
                if (!float.TryParse(defaultValue.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var floatDefault))
                    throw new InvalidOperationException($"Invalid float default value '{defaultValue}' for animator parameter '{parameterXml.Name}'.");
                return new AnimatorParameter(parameterXml.Name ?? string.Empty, type, floatValue: floatDefault);
            default:
                return new AnimatorParameter(parameterXml.Name ?? string.Empty, type);
        }
    }

    private static AnimatorParameterType ParseParameterType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new InvalidOperationException("Animator parameter type cannot be empty (expected 'bool', 'int', 'float' or 'trigger').");
        switch (type.Trim().ToLowerInvariant())
        {
            case "bool":
                return AnimatorParameterType.Bool;
            case "int":
                return AnimatorParameterType.Int;
            case "float":
                return AnimatorParameterType.Float;
            case "trigger":
                return AnimatorParameterType.Trigger;
            default:
                throw new InvalidOperationException($"Unknown animator parameter type '{type}' (expected 'bool', 'int', 'float' or 'trigger').");
        }
    }

    private static AnimatorConditionOperator ParseOperator(string? @operator)
    {
        if (string.IsNullOrWhiteSpace(@operator))
            throw new InvalidOperationException("Animator condition operator cannot be empty.");
        switch (@operator.Trim())
        {
            case "==":
            case "Equal":
                return AnimatorConditionOperator.Equal;
            case "!=":
            case "NotEqual":
                return AnimatorConditionOperator.NotEqual;
            case ">":
            case "Greater":
                return AnimatorConditionOperator.Greater;
            case "<":
            case "Less":
                return AnimatorConditionOperator.Less;
            case ">=":
            case "GreaterEqual":
                return AnimatorConditionOperator.GreaterEqual;
            case "<=":
            case "LessEqual":
                return AnimatorConditionOperator.LessEqual;
            case "true":
            case "IsTrue":
                return AnimatorConditionOperator.IsTrue;
            case "false":
            case "IsFalse":
                return AnimatorConditionOperator.IsFalse;
            case "any":
            case "Any":
                return AnimatorConditionOperator.Any;
            default:
                throw new InvalidOperationException($"Unknown animator condition operator '{@operator}' (expected '==', '!=', '>', '<', '>=', '<=', 'true', 'false' or 'any').");
        }
    }

    /// <summary>
    /// XML serializable class for an animator controller. Optional elements use defaults:
    /// <c>Looping</c>/<c>Speed</c> null (clip defaults), <c>HasExitTime</c> false,
    /// <c>Duration</c> 0, <c>ExitTime</c> 0.9, <c>IsDefault</c> false.
    /// </summary>
    [XmlRoot("AnimatorControllerData", Namespace = XmlNamespace)]
    public class AnimatorControllerDataXml
    {
        /// <summary>The parameter entries, in declaration order.</summary>
        [XmlElement("Parameter")]
        public List<ParameterXml>? Parameters { get; set; }

        /// <summary>The state entries, in declaration order.</summary>
        [XmlElement("State")]
        public List<StateXml>? States { get; set; }

        /// <summary>The transition entries, in declaration order.</summary>
        [XmlElement("Transition")]
        public List<TransitionXml>? Transitions { get; set; }

        /// <summary>XML serializable class for one parameter entry.</summary>
        public class ParameterXml
        {
            /// <summary>The parameter name.</summary>
            [XmlElement(IsNullable = true)]
            public string? Name { get; set; }

            /// <summary>The parameter type: "bool", "int", "float" or "trigger".</summary>
            [XmlElement(IsNullable = true)]
            public string? Type { get; set; }

            /// <summary>The default value as text, parsed according to <see cref="Type"/>.</summary>
            [XmlElement(IsNullable = true)]
            public string? DefaultValue { get; set; }
        }

        /// <summary>XML serializable class for one state entry.</summary>
        public class StateXml
        {
            /// <summary>The state name.</summary>
            [XmlElement(IsNullable = true)]
            public string? Name { get; set; }

            /// <summary>The <c>AnimationClipData</c> asset path backing this state.</summary>
            [XmlElement(IsNullable = true)]
            public string? Clip { get; set; }

            /// <summary>Looping override, or null to use the clip's wrap mode.</summary>
            [XmlElement(IsNullable = true)]
            public bool? Looping { get; set; }

            /// <summary>Speed override, or null for speed 1.</summary>
            [XmlElement(IsNullable = true)]
            public float? Speed { get; set; }

            /// <summary>Whether this is the default state (default false).</summary>
            [XmlElement(IsNullable = true)]
            public bool? IsDefault { get; set; }
        }

        /// <summary>XML serializable class for one transition entry.</summary>
        public class TransitionXml
        {
            /// <summary>The state this transition leaves.</summary>
            [XmlElement(IsNullable = true)]
            public string? From { get; set; }

            /// <summary>The state this transition enters.</summary>
            [XmlElement(IsNullable = true)]
            public string? To { get; set; }

            /// <summary>Whether <see cref="ExitTime"/> gates this transition (default false).</summary>
            [XmlElement(IsNullable = true)]
            public bool? HasExitTime { get; set; }

            /// <summary>The normalized time gating this transition (default 0.9).</summary>
            [XmlElement(IsNullable = true)]
            public float? ExitTime { get; set; }

            /// <summary>The crossfade duration in seconds (default 0).</summary>
            [XmlElement(IsNullable = true)]
            public float? Duration { get; set; }

            /// <summary>The conditions that must all hold, in declaration order.</summary>
            [XmlElement("Condition")]
            public List<ConditionXml>? Conditions { get; set; }
        }

        /// <summary>XML serializable class for one transition condition.</summary>
        public class ConditionXml
        {
            /// <summary>The parameter this condition reads.</summary>
            [XmlElement(IsNullable = true)]
            public string? Parameter { get; set; }

            /// <summary>The operator: "==", "!=", "&gt;", "&lt;", "&gt;=", "&lt;=", "true", "false" or "any".</summary>
            [XmlElement(IsNullable = true)]
            public string? Operator { get; set; }

            /// <summary>The condition value, parsed per parameter type at evaluation.</summary>
            [XmlElement(IsNullable = true)]
            public string? Value { get; set; }
        }
    }
}
