using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Serialization;
using CoreEssentials.Utils;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Assets;

/// <summary>The type of an <see cref="AnimatorParameter"/>.</summary>
public enum AnimatorParameterType
{
    /// <summary>A boolean parameter, set with <c>SetBool</c>.</summary>
    Bool,

    /// <summary>An integer parameter, set with <c>SetInteger</c>.</summary>
    Int,

    /// <summary>A floating-point parameter, set with <c>SetFloat</c>.</summary>
    Float,

    /// <summary>A trigger parameter, set with <c>SetTrigger</c> and consumed by transitions.</summary>
    Trigger,
}

/// <summary>The comparison an <see cref="AnimatorCondition"/> applies between a parameter and its value.</summary>
public enum AnimatorConditionOperator
{
    /// <summary>Parameter equals the condition value (==).</summary>
    Equal,

    /// <summary>Parameter does not equal the condition value (!=).</summary>
    NotEqual,

    /// <summary>Parameter is greater than the condition value (&gt;).</summary>
    Greater,

    /// <summary>Parameter is less than the condition value (&lt;).</summary>
    Less,

    /// <summary>Parameter is greater than or equal to the condition value (&gt;=).</summary>
    GreaterEqual,

    /// <summary>Parameter is less than or equal to the condition value (&lt;=).</summary>
    LessEqual,

    /// <summary>Boolean parameter is true (or a numeric parameter is non-zero).</summary>
    IsTrue,

    /// <summary>Boolean parameter is false (or a numeric parameter is zero).</summary>
    IsFalse,

    /// <summary>The condition is always satisfied, regardless of the parameter value.</summary>
    Any,
}

/// <summary>
/// A named state-machine parameter with a typed default value. The typed defaults matching
/// <see cref="Type"/> are populated (<see cref="BoolValue"/>, <see cref="IntValue"/> or
/// <see cref="FloatValue"/>); triggers have no default value.
/// </summary>
public class AnimatorParameter
{
    /// <summary>Gets the parameter name.</summary>
    public string Name { get; }

    /// <summary>Gets the parameter type.</summary>
    public AnimatorParameterType Type { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Bool"/> parameter.</summary>
    public bool BoolValue { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Int"/> parameter.</summary>
    public int IntValue { get; }

    /// <summary>Gets the default value for a <see cref="AnimatorParameterType.Float"/> parameter.</summary>
    public float FloatValue { get; }

    /// <summary>Gets whether a trigger is in its default (unset) state. Always false.</summary>
    public bool TriggerIsDefault => false;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorParameter"/> class.
    /// </summary>
    /// <param name="name">The parameter name; cannot be null or empty.</param>
    /// <param name="type">The parameter type.</param>
    /// <param name="boolValue">Default value for a <see cref="AnimatorParameterType.Bool"/> parameter.</param>
    /// <param name="intValue">Default value for a <see cref="AnimatorParameterType.Int"/> parameter.</param>
    /// <param name="floatValue">Default value for a <see cref="AnimatorParameterType.Float"/> parameter.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty, or <paramref name="type"/> is not a defined value.</exception>
    public AnimatorParameter(
        string name,
        AnimatorParameterType type,
        bool boolValue = false,
        int intValue = 0,
        float floatValue = 0f)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Parameter name cannot be null or empty.", nameof(name));
        if (!Enum.IsDefined(typeof(AnimatorParameterType), type))
            throw new ArgumentException($"Unknown animator parameter type value '{type}'.", nameof(type));

        Name = name;
        Type = type;
        BoolValue = boolValue;
        IntValue = intValue;
        FloatValue = floatValue;
    }
}

/// <summary>
/// One state of an <see cref="AnimatorControllerAsset"/>: a named clip binding with optional
/// playback overrides. A null <see cref="Looping"/> or <see cref="Speed"/> leaves the clip's
/// own wrap mode / the default speed of 1 in effect.
/// </summary>
public class AnimatorState
{
    /// <summary>Gets the state name.</summary>
    public string Name { get; }

    /// <summary>Gets the <see cref="AnimationClipAsset"/> path backing this state (e.g. "Animations/idle.xml").</summary>
    public string ClipAsset { get; }

    /// <summary>Gets the looping override, or null to use the clip's wrap mode.</summary>
    public bool? Looping { get; }

    /// <summary>Gets the speed override, or null to play at speed 1.</summary>
    public float? Speed { get; }

    /// <summary>Gets whether this is the default state entered on attach.</summary>
    public bool IsDefault { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorState"/> class.
    /// </summary>
    /// <param name="name">The state name; cannot be null or empty.</param>
    /// <param name="clipAsset">The <see cref="AnimationClipAsset"/> path backing this state.</param>
    /// <param name="looping">Looping override, or null to use the clip's wrap mode.</param>
    /// <param name="speed">Speed override, or null for speed 1.</param>
    /// <param name="isDefault">Whether this is the default state.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty.</exception>
    public AnimatorState(
        string name,
        string clipAsset,
        bool? looping = null,
        float? speed = null,
        bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("State name cannot be null or empty.", nameof(name));

        Name = name;
        ClipAsset = clipAsset ?? string.Empty;
        Looping = looping;
        Speed = speed;
        IsDefault = isDefault;
    }
}

/// <summary>
/// One condition on an <see cref="AnimatorTransition"/>: a parameter compared against
/// <see cref="Value"/> parsed according to the parameter's type at evaluation time.
/// </summary>
public class AnimatorCondition
{
    /// <summary>Gets the name of the parameter this condition reads.</summary>
    public string Parameter { get; }

    /// <summary>Gets the comparison applied between the parameter value and <see cref="Value"/>.</summary>
    public AnimatorConditionOperator Operator { get; }

    /// <summary>Gets the condition value as written in XML; parsed per parameter type when evaluated.</summary>
    public string Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorCondition"/> class.
    /// </summary>
    /// <param name="parameter">The parameter name; cannot be null or empty.</param>
    /// <param name="operator">The comparison operator.</param>
    /// <param name="value">The condition value, parsed per parameter type at evaluation.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="parameter"/> is null or empty, or <paramref name="operator"/> is not a defined value.</exception>
    public AnimatorCondition(string parameter, AnimatorConditionOperator @operator, string value = "")
    {
        if (string.IsNullOrWhiteSpace(parameter))
            throw new ArgumentException("Condition parameter cannot be null or empty.", nameof(parameter));
        if (!Enum.IsDefined(typeof(AnimatorConditionOperator), @operator))
            throw new ArgumentException($"Unknown animator condition operator value '{@operator}'.", nameof(@operator));

        Parameter = parameter;
        Operator = @operator;
        Value = value ?? string.Empty;
    }
}

/// <summary>
/// A transition from one <see cref="AnimatorState"/> to another. Taken when every
/// <see cref="Conditions"/> entry holds and, when <see cref="HasExitTime"/> is set, the
/// current clip's normalized time has reached <see cref="ExitTime"/>.
/// </summary>
public class AnimatorTransition
{
    /// <summary>Gets the name of the state this transition leaves.</summary>
    public string From { get; }

    /// <summary>Gets the name of the state this transition enters.</summary>
    public string To { get; }

    /// <summary>Gets whether <see cref="ExitTime"/> gates this transition.</summary>
    public bool HasExitTime { get; }

    /// <summary>Gets the normalized time (0 to 1) the current clip must reach before this transition can fire.</summary>
    public float ExitTime { get; }

    /// <summary>Gets the crossfade duration in seconds; 0 switches immediately.</summary>
    public float Duration { get; }

    /// <summary>Gets the conditions that must all hold for this transition, in declaration order.</summary>
    public IReadOnlyList<AnimatorCondition> Conditions { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimatorTransition"/> class.
    /// </summary>
    /// <param name="from">The state name this transition leaves.</param>
    /// <param name="to">The state name this transition enters.</param>
    /// <param name="conditions">The conditions that must all hold.</param>
    /// <param name="hasExitTime">Whether <paramref name="exitTime"/> gates this transition.</param>
    /// <param name="exitTime">The normalized time gating this transition (default 0.9).</param>
    /// <param name="duration">The crossfade duration in seconds (default 0, immediate).</param>
    public AnimatorTransition(
        string from,
        string to,
        IEnumerable<AnimatorCondition>? conditions = null,
        bool hasExitTime = false,
        float exitTime = 0.9f,
        float duration = 0f)
    {
        if (string.IsNullOrWhiteSpace(from))
            throw new ArgumentException("Transition 'From' state cannot be null or empty.", nameof(from));
        if (string.IsNullOrWhiteSpace(to))
            throw new ArgumentException("Transition 'To' state cannot be null or empty.", nameof(to));

        From = from;
        To = to;
        HasExitTime = hasExitTime;
        ExitTime = exitTime;
        Duration = duration;
        var list = new List<AnimatorCondition>();
        if (conditions != null)
        {
            foreach (var condition in conditions)
            {
                if (condition == null)
                    throw new ArgumentNullException(nameof(conditions), "Transition conditions cannot contain null entries.");
                list.Add(condition);
            }
        }
        Conditions = list;
    }
}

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
