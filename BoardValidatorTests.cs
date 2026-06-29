using Xunit;
using FrogChess.Server.Models;
using FrogChess.Server.Services;

namespace FrogChess.Server.Tests;

public class BoardValidatorTests
{
    private readonly BoardValidator _validator;

    public BoardValidatorTests()
    {
        _validator = new BoardValidator();
    }

    [Fact]
    public void ValidateJumpSequence_ValidJump_ShouldSucceed()
    {
        // Arrange
        var game = CreateTestGame();
        var from = new Position(0, 0);
        var jumped = new Position(1, 1);
        var to = new Position(2, 2);
        game.Board[from] = FrogColor.White;
        game.Board[jumped] = FrogColor.Black;

        // Act
        var result = _validator.ValidateJumpSequence(game, new List<Position> { from, to }, FrogColor.White, true);

        // Assert
        Assert.True(result.Success);
    }

    [Fact]
    public void ValidateJumpSequence_NoFrogAtStart_ShouldFail()
    {
        // Arrange
        var game = CreateTestGame();
        var from = new Position(0, 0);
        var to = new Position(2, 2);

        // Act
        var result = _validator.ValidateJumpSequence(game, new List<Position> { from, to }, FrogColor.White, true);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("No frog", result.Message);
    }

    [Fact]
    public void ValidateJumpSequence_NoFrogToJumpOver_ShouldFail()
    {
        // Arrange
        var game = CreateTestGame();
        var from = new Position(0, 0);
        var to = new Position(2, 2);
        game.Board[from] = FrogColor.White;

        // Act
        var result = _validator.ValidateJumpSequence(game, new List<Position> { from, to }, FrogColor.White, true);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("No frog to jump over", result.Message);
    }

    [Fact]
    public void ValidateJumpSequence_TargetOccupied_ShouldFail()
    {
        // Arrange
        var game = CreateTestGame();
        var from = new Position(0, 0);
        var jumped = new Position(1, 1);
        var to = new Position(2, 2);
        game.Board[from] = FrogColor.White;
        game.Board[jumped] = FrogColor.Black;
        game.Board[to] = FrogColor.White;

        // Act
        var result = _validator.ValidateJumpSequence(game, new List<Position> { from, to }, FrogColor.White, true);

        // Assert
        Assert.False(result.Success);
        Assert.Contains("occupied", result.Message);
    }

    [Fact]
    public void GetJumpedPosition_ValidJump_ShouldReturnCorrectPosition()
    {
        // Arrange
        var from = new Position(0, 0);
        var to = new Position(2, 2);

        // Act
        var jumped = _validator.GetJumpedPosition(from, to);

        // Assert
        Assert.NotNull(jumped);
        Assert.Equal(1, jumped.Row);
        Assert.Equal(1, jumped.Col);
    }

    [Fact]
    public void GetJumpedPosition_InvalidJump_ShouldReturnNull()
    {
        // Arrange
        var from = new Position(0, 0);
        var to = new Position(3, 3); // Не 2 клетки

        // Act
        var jumped = _validator.GetJumpedPosition(from, to);

        // Assert
        Assert.Null(jumped);
    }

    private GameState CreateTestGame()
    {
        var game = new GameState
        {
            GameId = "TEST",
            Board = new Dictionary<Position, FrogColor>(),
            WhitePlayer = new Player { Name = "Test1", ConnectionId = "conn1", Color = FrogColor.White },
            BlackPlayer = new Player { Name = "Test2", ConnectionId = "conn2", Color = FrogColor.Black },
            Status = GameStatus.InProgress
        };
        return game;
    }
}