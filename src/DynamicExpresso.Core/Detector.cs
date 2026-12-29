using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using DynamicExpresso.Parsing;

namespace DynamicExpresso
{
	internal class Detector
	{
		private readonly ParserSettings _settings;

		// Safety net, because the expression can come from an untrusted source.
		private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

		// An identifier can't start in the middle of another one: the characters that are excluded before
		// an identifier have to be the same as the characters allowed inside of it (\w is not enough,
		// it doesn't contain \p{Nl}, \p{Mc} and \p{Cf}).
		private const string IdentifierPart = @"\p{L}\p{Nl}\p{Nd}\p{Mn}\p{Mc}\p{Pc}\p{Cf}_";

		private static readonly Regex RootIdentifierDetectionRegex =
			new Regex($@"(?<![{IdentifierPart}@])(?<id>@?[\p{{L}}\p{{Nl}}_][{IdentifierPart}]*)", RegexOptions.Compiled, RegexTimeout);

		private static readonly string Id = RootIdentifierDetectionRegex.ToString();
		private static readonly string Type = Id.Replace("<id>", "<type>");
		private static readonly string LambdaParameter = $@"(?<withtype>({Type}\s+)?{Id})";

		private static readonly Regex LambdaDetectionRegex =
			new Regex($@"(\({LambdaParameter}(\s*,\s*{LambdaParameter})*\)|(?<withtype>{Id}))\s*=>",
				RegexOptions.Compiled, RegexTimeout);

		private static readonly Regex StringDetectionRegex =
			new Regex(@"(?<!\\)?"".*?(?<!\\)""", RegexOptions.Compiled, RegexTimeout);

		private static readonly Regex CharDetectionRegex =
			new Regex(@"(?<!\\)?'.{1,2}?(?<!\\)'", RegexOptions.Compiled, RegexTimeout);

		public Detector(ParserSettings settings)
		{
			_settings = settings;
		}

		public IdentifiersInfo DetectIdentifiers(string expression, DetectorOptions option)
		{
			expression = PrepareExpression(expression);

			var unknownIdentifiers = new HashSet<string>(_settings.KeyComparer);
			var knownIdentifiers = new HashSet<Identifier>();
			var knownTypes = new HashSet<ReferenceType>();

			// find lambda parameters
			var lambdaParameters = new Dictionary<string, Identifier>();
			foreach (Match match in LambdaDetectionRegex.Matches(expression))
			{
				var withtypes = match.Groups["withtype"].Captures;
				var types = match.Groups["type"].Captures;
				var identifiers = match.Groups["id"].Captures;

				// match identifier with its type
				var t = 0;
				for (var i = 0; i < withtypes.Count; i++)
				{
					var withtype = withtypes[i].Value;
					var identifier = identifiers[i].Value;
					var type = typeof(object);
					if (withtype != identifier)
					{
						var typeName = types[t].Value;
						if (_settings.KnownTypes.TryGetValue(typeName, out var knownType))
							type = knownType.Type;

						t++;
					}

					// there might be several lambda parameters with the same name
					//  -> in that case, we ignore the detected type
					if (lambdaParameters.TryGetValue(identifier, out var already) &&
						already.Expression.Type != type)
						type = typeof(object);

					var defaultValue = type.IsValueType ? Activator.CreateInstance(type) : null;
					lambdaParameters[identifier] = new Identifier(identifier, Expression.Constant(defaultValue, type));
				}
			}

			foreach (Match match in RootIdentifierDetectionRegex.Matches(expression))
			{
				var idGroup = match.Groups["id"];
				var identifier = idGroup.Value;

				if (IsReservedKeyword(identifier))
					continue;

				if (option == DetectorOptions.None && idGroup.Index > 0)
				{
					var previousChar = expression[idGroup.Index - 1];

					// don't consider member accesses as identifiers (e.g. "x.Length" will only return x but not Length)
					if (previousChar == '.')
						continue;

					// don't consider number literals as identifiers
					if (char.IsDigit(previousChar))
						continue;
				}

				if (_settings.Identifiers.TryGetValue(identifier, out var knownIdentifier))
					knownIdentifiers.Add(knownIdentifier);
				else if (lambdaParameters.TryGetValue(identifier, out var knownLambdaParam))
					knownIdentifiers.Add(knownLambdaParam);
				else if (_settings.KnownTypes.TryGetValue(identifier, out var knownType) ||
					TryGetGenericType(expression, idGroup, out knownType))
					knownTypes.Add(knownType);
				else
					unknownIdentifiers.Add(identifier);
			}

			return new IdentifiersInfo(unknownIdentifiers, knownIdentifiers, knownTypes);
		}

		private bool TryGetGenericType(string expression, Group identifier, out ReferenceType type)
		{
			type = null;
			var i = identifier.Index + identifier.Length;
			while (i < expression.Length && char.IsWhiteSpace(expression[i]))
				i++;

			if (i == expression.Length || expression[i] != '<')
				return false;

			// Only commas outside nested type arguments and array ranks affect this type's arity.
			var arity = 1;
			var depth = 0;
			for (i++; i < expression.Length; i++)
			{
				var c = expression[i];
				switch (c)
				{
					case '<':
					case '[':
						depth++;
						break;
					case '>' when depth == 0:
						return _settings.KnownTypes.TryGetValue($"{identifier.Value}`{arity}", out type);
					case '>':
					case ']':
						depth--;
						break;
					case ',':
						if (depth == 0)
							arity++;
						break;
					default:
						// A less-than comparison can also follow an identifier.
						if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) && c != '_' && c != '@' && c != '?')
							return false;
						break;
				}
			}

			return false;
		}

		private static string PrepareExpression(string expression)
		{
			expression = expression ?? string.Empty;

			expression = RemoveStringLiterals(expression);

			expression = RemoveCharLiterals(expression);

			return expression;
		}

		private static string RemoveStringLiterals(string expression)
		{
			return StringDetectionRegex.Replace(expression, "");
		}

		private static string RemoveCharLiterals(string expression)
		{
			return CharDetectionRegex.Replace(expression, "");
		}

		private bool IsReservedKeyword(string identifier)
		{
			return ParserConstants.ReservedKeywords.Contains(identifier, _settings.KeyComparer);
		}
	}
}
