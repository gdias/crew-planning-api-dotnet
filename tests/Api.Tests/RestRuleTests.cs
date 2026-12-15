using Api.Domain;
namespace Api.Tests;

public class RestRuleTests
{
        private static readonly DateTimeOffset PreviousEnd =
        new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

        [Theory]
        [InlineData(13, true)]   // repos suffisant
        [InlineData(12, true)]   // pile à la limite
        [InlineData(11, false)]  // repos insuffisant

        public void HasEnoughRest_checks_minimum_rest(int restHours, bool expected)
        {
            var nextStart = PreviousEnd.AddHours(restHours);

            Assert.Equal(expected, RestRule.HasEnoughRest(PreviousEnd, nextStart));
        }
    }