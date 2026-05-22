using Orientir.Application.Common.Exceptions;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Sessions.Services;

/// <summary>
/// Вычисляет фактическое значение ключа теста для типов Scale, Formula, SumOfScales и ComplexCondition.
/// </summary>
public interface ITestKeyActualScoreEvaluator
{
    decimal Evaluate(TestKey key, SessionCalculationResult calculation);
}

public sealed class TestKeyActualScoreEvaluator : ITestKeyActualScoreEvaluator
{
    public decimal Evaluate(TestKey key, SessionCalculationResult calculation)
    {
        try
        {
            return key.CheckType switch
            {
                CheckType.Scale => GetScaleScore(key.Parameter, calculation),
                CheckType.Formula => EvaluateFormula(key.Parameter, calculation),
                CheckType.SumOfScales => EvaluateSumOfScales(key.Parameter, calculation),
                CheckType.ComplexCondition => EvaluateComplexCondition(key.Parameter, calculation) ? 1m : 0m,
                _ => throw new AppException($"Неподдерживаемый тип проверки: {key.CheckType}.")
            };
        }
        catch (DivideByZeroException)
        {
            throw new AppException($"Ошибка в формуле ключа теста: деление на ноль. Проверьте корректность формулы '{key.Parameter}'.");
        }
        catch (AppException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AppException($"Ошибка при вычислении ключа теста: {ex.Message}");
        }
    }

    public decimal EvaluateFormula(string expression, SessionCalculationResult calculation)
    {
        var parser = new FormulaParser(expression, calculation);
        return parser.Parse();
    }

    public decimal EvaluateSumOfScales(string parameter, SessionCalculationResult calculation)
    {
        if (string.IsNullOrWhiteSpace(parameter))
            throw new AppException("Параметр SumOfScales не должен быть пустым.");

        var codes = parameter
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(code => code.ToUpperInvariant())
            .ToArray();

        if (codes.Length == 0)
            throw new AppException("Параметр SumOfScales не содержит кодов шкал.");

        decimal sum = 0m;
        foreach (var code in codes)
            sum += GetScaleScore(code, calculation);

        return sum;
    }

    public bool EvaluateComplexCondition(string expression, SessionCalculationResult calculation)
    {
        var parser = new ComplexConditionParser(expression, calculation);
        return parser.Parse();
    }

    private static decimal GetScaleScore(string rawCode, SessionCalculationResult calculation)
    {
        var code = rawCode.Trim().ToUpperInvariant();
        if (!calculation.KnownScaleCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            throw new AppException($"Шкала «{code}» не найдена в рассчитанных данных сессии.");

        return calculation.ScoresByCode.TryGetValue(code, out var value) ? value : 0m;
    }

    private static decimal GetRiskScore(string rawCode, SessionCalculationResult calculation)
    {
        var code = rawCode.Trim().ToUpperInvariant();
        if (!calculation.KnownScaleCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
            throw new AppException($"Шкала «{code}» не найдена в рассчитанных данных сессии.");

        return calculation.RiskScoresByCode.TryGetValue(code, out var value) ? value : 0m;
    }

    private sealed class FormulaParser(string expression, SessionCalculationResult calculation)
    {
        private readonly string _expression = expression ?? string.Empty;
        private int _position;
        private Token _current = default;

        public decimal Parse()
        {
            NextToken();
            var result = ParseExpression();
            Expect(TokenType.End);
            return result;
        }

        private decimal ParseExpression()
        {
            var left = ParseTerm();

            while (_current.Type is TokenType.Plus or TokenType.Minus)
            {
                var operation = _current.Type;
                NextToken();
                var right = ParseTerm();
                left = operation == TokenType.Plus ? left + right : left - right;
            }

            return left;
        }

        private decimal ParseTerm()
        {
            var left = ParseFactor();

            while (_current.Type is TokenType.Multiply or TokenType.Divide)
            {
                var operation = _current.Type;
                NextToken();
                var right = ParseFactor();

                if (operation == TokenType.Multiply)
                {
                    left *= right;
                    continue;
                }

                if (right == 0m)
                    throw new AppException("Деление на ноль в формуле невозможно.");

                left /= right;
            }

            return left;
        }

        private decimal ParseFactor()
        {
            switch (_current.Type)
            {
                case TokenType.Number:
                {
                    var value = _current.NumberValue;
                    NextToken();
                    return value;
                }

                case TokenType.Identifier:
                {
                    var code = _current.Text;
                    NextToken();
                    return GetScaleScore(code, calculation);
                }

                case TokenType.QuestionReference:
                {
                    var questionNumber = _current.QuestionNumber;
                    NextToken();
                    if (!calculation.QuestionScoresByNumber.TryGetValue(questionNumber, out var questionScore))
                    {
                        throw new AppException(
                            $"В формуле используется вопрос [{questionNumber}], но он отсутствует в рассчитанных ответах сессии.");
                    }

                    return questionScore;
                }

                case TokenType.Plus:
                    NextToken();
                    return ParseFactor();

                case TokenType.Minus:
                    NextToken();
                    return -ParseFactor();

                case TokenType.LeftParen:
                    NextToken();
                    var nested = ParseExpression();
                    Expect(TokenType.RightParen);
                    return nested;

                default:
                    throw new AppException($"Не удалось разобрать формулу возле позиции {_position}.");
            }
        }

        private void Expect(TokenType expectedType)
        {
            if (_current.Type != expectedType)
                throw new AppException($"Ожидался токен {expectedType}, но найден {_current.Type}.");

            NextToken();
        }

        private void NextToken()
        {
            SkipWhitespace();

            if (_position >= _expression.Length)
            {
                _current = new Token(TokenType.End);
                return;
            }

            var ch = _expression[_position];

            if (ch is '+' or '-' || ch == '−' || ch is '*' or '/' or '(' or ')')
            {
                _position++;
                _current = ch switch
                {
                    '+' => new Token(TokenType.Plus),
                    '-' or '−' => new Token(TokenType.Minus),
                    '*' => new Token(TokenType.Multiply),
                    '/' => new Token(TokenType.Divide),
                    '(' => new Token(TokenType.LeftParen),
                    ')' => new Token(TokenType.RightParen),
                    _ => throw new AppException($"Недопустимый символ формулы: {ch}.")
                };
                return;
            }

            if (ch == '[')
            {
                _position++;
                var start = _position;
                while (_position < _expression.Length && char.IsDigit(_expression[_position]))
                    _position++;

                if (start == _position || _position >= _expression.Length || _expression[_position] != ']')
                    throw new AppException("Неверный формат ссылки на вопрос. Ожидается [N].");

                var numberText = _expression[start.._position];
                _position++;
                _current = new Token(TokenType.QuestionReference) { QuestionNumber = int.Parse(numberText) };
                return;
            }

            if (char.IsDigit(ch))
            {
                var start = _position;
                while (_position < _expression.Length &&
                       (char.IsDigit(_expression[_position]) || _expression[_position] is '.' or ','))
                {
                    _position++;
                }

                var numberText = _expression[start.._position].Replace(',', '.');
                if (!decimal.TryParse(numberText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
                    throw new AppException($"Не удалось разобрать число «{numberText}» в формуле.");

                _current = new Token(TokenType.Number) { NumberValue = number };
                return;
            }

            if (char.IsLetter(ch) || ch == '_')
            {
                var start = _position;
                while (_position < _expression.Length &&
                       (char.IsLetterOrDigit(_expression[_position]) || _expression[_position] == '_'))
                {
                    _position++;
                }

                _current = new Token(TokenType.Identifier)
                {
                    Text = _expression[start.._position].ToUpperInvariant()
                };
                return;
            }

            throw new AppException($"Недопустимый символ формулы: {ch}.");
        }

        private void SkipWhitespace()
        {
            while (_position < _expression.Length && char.IsWhiteSpace(_expression[_position]))
                _position++;
        }

        private readonly record struct Token(TokenType Type)
        {
            public string Text { get; init; } = string.Empty;
            public decimal NumberValue { get; init; }
            public int QuestionNumber { get; init; }
        }

        private enum TokenType
        {
            End,
            Number,
            Identifier,
            QuestionReference,
            Plus,
            Minus,
            Multiply,
            Divide,
            LeftParen,
            RightParen
        }
    }

    private sealed class ComplexConditionParser(string expression, SessionCalculationResult calculation)
    {
        private readonly string _expression = expression ?? string.Empty;
        private int _position;
        private ConditionToken _current = default;

        public bool Parse()
        {
            NextToken();
            var result = ParseOr();
            Expect(ConditionTokenType.End);
            return result;
        }

        private bool ParseOr()
        {
            var left = ParseAnd();
            while (_current.Type == ConditionTokenType.Or)
            {
                NextToken();
                var right = ParseAnd();
                left = left || right;
            }

            return left;
        }

        private bool ParseAnd()
        {
            var left = ParseCondition();
            while (_current.Type == ConditionTokenType.And)
            {
                NextToken();
                var right = ParseCondition();
                left = left && right;
            }

            return left;
        }

        private bool ParseCondition()
        {
            if (_current.Type == ConditionTokenType.LeftParen)
            {
                NextToken();
                var nested = ParseOr();
                Expect(ConditionTokenType.RightParen);
                return nested;
            }

            var left = ParseArithmeticExpression();
            var comparison = _current.Type;
            if (comparison is not (ConditionTokenType.Equal or ConditionTokenType.NotEqual or ConditionTokenType.Less or ConditionTokenType.LessOrEqual or ConditionTokenType.Greater or ConditionTokenType.GreaterOrEqual))
                throw new AppException("В ComplexCondition отсутствует оператор сравнения.");

            NextToken();
            var right = ParseArithmeticExpression();

            return comparison switch
            {
                ConditionTokenType.Equal => left == right,
                ConditionTokenType.NotEqual => left != right,
                ConditionTokenType.Less => left < right,
                ConditionTokenType.LessOrEqual => left <= right,
                ConditionTokenType.Greater => left > right,
                ConditionTokenType.GreaterOrEqual => left >= right,
                _ => false
            };
        }

        private decimal ParseArithmeticExpression()
        {
            var left = ParseArithmeticTerm();
            while (_current.Type is ConditionTokenType.Plus or ConditionTokenType.Minus)
            {
                var operation = _current.Type;
                NextToken();
                var right = ParseArithmeticTerm();
                left = operation == ConditionTokenType.Plus ? left + right : left - right;
            }

            return left;
        }

        private decimal ParseArithmeticTerm()
        {
            var left = ParseArithmeticFactor();
            while (_current.Type is ConditionTokenType.Multiply or ConditionTokenType.Divide)
            {
                var operation = _current.Type;
                NextToken();
                var right = ParseArithmeticFactor();
                if (operation == ConditionTokenType.Multiply)
                {
                    left *= right;
                    continue;
                }

                if (right == 0m)
                    throw new AppException("Деление на ноль в ComplexCondition невозможно.");

                left /= right;
            }

            return left;
        }

        private decimal ParseArithmeticFactor()
        {
            switch (_current.Type)
            {
                case ConditionTokenType.Number:
                {
                    var value = _current.NumberValue;
                    NextToken();
                    return value;
                }
                case ConditionTokenType.Identifier:
                {
                    var code = _current.Text;
                    var useRisk = _current.UseRisk;
                    NextToken();
                    return useRisk ? GetRiskScore(code, calculation) : GetScaleScore(code, calculation);
                }
                case ConditionTokenType.QuestionReference:
                {
                    var questionNumber = _current.QuestionNumber;
                    NextToken();
                    if (!calculation.QuestionScoresByNumber.TryGetValue(questionNumber, out var questionScore))
                        throw new AppException($"В условии используется вопрос [{questionNumber}], но он отсутствует в рассчитанных ответах сессии.");

                    return questionScore;
                }
                case ConditionTokenType.Plus:
                    NextToken();
                    return ParseArithmeticFactor();
                case ConditionTokenType.Minus:
                    NextToken();
                    return -ParseArithmeticFactor();
                case ConditionTokenType.LeftParen:
                    NextToken();
                    var nested = ParseArithmeticExpression();
                    Expect(ConditionTokenType.RightParen);
                    return nested;
                default:
                    throw new AppException($"Не удалось разобрать ComplexCondition возле позиции {_position}.");
            }
        }

        private void Expect(ConditionTokenType expectedType)
        {
            if (_current.Type != expectedType)
                throw new AppException($"Ожидался токен {expectedType}, но найден {_current.Type}.");

            NextToken();
        }

        private void NextToken()
        {
            SkipWhitespace();

            if (_position >= _expression.Length)
            {
                _current = new ConditionToken(ConditionTokenType.End);
                return;
            }

            var ch = _expression[_position];
            var next = _position + 1 < _expression.Length ? _expression[_position + 1] : '\0';

            if (ch == '<' && next == '=') { _position += 2; _current = new ConditionToken(ConditionTokenType.LessOrEqual); return; }
            if (ch == '>' && next == '=') { _position += 2; _current = new ConditionToken(ConditionTokenType.GreaterOrEqual); return; }
            if (ch == '<' && next == '>') { _position += 2; _current = new ConditionToken(ConditionTokenType.NotEqual); return; }
            if (ch == '!' && next == '=') { _position += 2; _current = new ConditionToken(ConditionTokenType.NotEqual); return; }

            if (ch is '=' or '<' or '>' or '+' or '-' || ch == '−' || ch is '*' or '/' or '(' or ')')
            {
                _position++;
                _current = ch switch
                {
                    '=' => new ConditionToken(ConditionTokenType.Equal),
                    '<' => new ConditionToken(ConditionTokenType.Less),
                    '>' => new ConditionToken(ConditionTokenType.Greater),
                    '+' => new ConditionToken(ConditionTokenType.Plus),
                    '-' or '−' => new ConditionToken(ConditionTokenType.Minus),
                    '*' => new ConditionToken(ConditionTokenType.Multiply),
                    '/' => new ConditionToken(ConditionTokenType.Divide),
                    '(' => new ConditionToken(ConditionTokenType.LeftParen),
                    ')' => new ConditionToken(ConditionTokenType.RightParen),
                    _ => throw new AppException($"Недопустимый символ условия: {ch}.")
                };
                return;
            }

            if (ch == '[')
            {
                _position++;
                var start = _position;
                while (_position < _expression.Length && char.IsDigit(_expression[_position]))
                    _position++;

                if (start == _position || _position >= _expression.Length || _expression[_position] != ']')
                    throw new AppException("Неверный формат ссылки на вопрос. Ожидается [N].");

                var numberText = _expression[start.._position];
                _position++;
                _current = new ConditionToken(ConditionTokenType.QuestionReference) { QuestionNumber = int.Parse(numberText) };
                return;
            }

            if (char.IsDigit(ch))
            {
                var start = _position;
                while (_position < _expression.Length && (char.IsDigit(_expression[_position]) || _expression[_position] is '.' or ','))
                    _position++;

                var numberText = _expression[start.._position].Replace(',', '.');
                if (!decimal.TryParse(numberText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var number))
                    throw new AppException($"Не удалось разобрать число «{numberText}» в условии.");

                _current = new ConditionToken(ConditionTokenType.Number) { NumberValue = number };
                return;
            }

            if (char.IsLetter(ch) || ch == '_')
            {
                var start = _position;
                while (_position < _expression.Length && (char.IsLetterOrDigit(_expression[_position]) || _expression[_position] == '_'))
                    _position++;

                var text = _expression[start.._position];
                var normalized = text.ToUpperInvariant();

                if (normalized is "И" or "AND") { _current = new ConditionToken(ConditionTokenType.And); return; }
                if (normalized is "ИЛИ" or "OR") { _current = new ConditionToken(ConditionTokenType.Or); return; }

                var useRisk = false;
                if (_position < _expression.Length &&
                    _expression[_position] == '*' &&
                    (_position + 1 >= _expression.Length || char.IsWhiteSpace(_expression[_position + 1]) || _expression[_position + 1] is ')' or '=' or '<' or '>'))
                {
                    useRisk = true;
                    _position++;
                }

                _current = new ConditionToken(ConditionTokenType.Identifier)
                {
                    Text = normalized,
                    UseRisk = useRisk
                };
                return;
            }

            throw new AppException($"Недопустимый символ условия: {ch}.");
        }

        private void SkipWhitespace()
        {
            while (_position < _expression.Length && char.IsWhiteSpace(_expression[_position]))
                _position++;
        }

        private readonly record struct ConditionToken(ConditionTokenType Type)
        {
            public string Text { get; init; } = string.Empty;
            public decimal NumberValue { get; init; }
            public int QuestionNumber { get; init; }
            public bool UseRisk { get; init; }
        }

        private enum ConditionTokenType
        {
            End, Number, Identifier, QuestionReference, Plus, Minus, Multiply, Divide, LeftParen, RightParen,
            Equal, NotEqual, Less, LessOrEqual, Greater, GreaterOrEqual, And, Or
        }
    }
}
