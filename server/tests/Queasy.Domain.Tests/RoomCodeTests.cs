using Queasy.Domain.Games;

namespace Queasy.Domain.Tests;

public class RoomCodeTests
{
    [Fact]
    public void Generated_codes_are_six_digits()
    {
        for (var i = 0; i < 1000; i++)
        {
            var code = RoomCode.Generate().Value;

            Assert.Equal(RoomCode.Length, code.Length);
            Assert.All(code, c => Assert.True(char.IsAsciiDigit(c)));
        }
    }

    [Theory]
    [InlineData("012345", "012345")]
    [InlineData(" 987654 ", "987654")]
    public void Parses_six_digit_codes(string input, string expected)
    {
        Assert.True(RoomCode.TryParse(input, out var code));
        Assert.Equal(expected, code.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("١٢٣٤٥٦")]
    public void Rejects_anything_else(string? input)
    {
        Assert.False(RoomCode.TryParse(input, out _));
    }
}
