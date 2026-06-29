using Xunit;
using FrogChess.Server.Models;
using FrogChess.Server.Services;

namespace FrogChess.Server.Tests;

public class GameManagerTests
{
    private readonly GameManager _gameManager;

    public GameManagerTests()
    {
        _gameManager = new GameManager();
    }

    [Fact]
    public void CreateGame_ShouldReturnGameId()
    {
        // Act
        var gameId = _gameManager.CreateGame("TestPlayer", "conn1");

        // Assert
        Assert.NotNull(gameId);
        Assert.NotEmpty(gameId);
        Assert.Equal(8, gameId.Length);
    }

    [Fact]
    public void JoinGame_ValidGame_ShouldSucceed()
    {
        // Arrange
        var gameId = _gameManager.CreateGame("Player1", "conn1");

        // Act
        var result = _gameManager.JoinGame(gameId, "Player2", "conn2");

        // Assert
        Assert.True(result);
        var game = _gameManager.GetGame(gameId);
        Assert.NotNull(game);
        Assert.NotNull(game.WhitePlayer);
        Assert.NotNull(game.BlackPlayer);
    }

    [Fact]
    public void JoinGame_GameNotFound_ShouldFail()
    {
        // Act
        var result = _gameManager.JoinGame("NOTEXIST", "Player2", "conn2");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void JoinGame_GameAlreadyHasBlackPlayer_ShouldFail()
    {
        // Arrange
        var gameId = _gameManager.CreateGame("Player1", "conn1");
        _gameManager.JoinGame(gameId, "Player2", "conn2");

        // Act
        var result = _gameManager.JoinGame(gameId, "Player3", "conn3");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetGameByConnection_ShouldReturnCorrectGame()
    {
        // Arrange
        var gameId = _gameManager.CreateGame("Player1", "conn1");
        _gameManager.JoinGame(gameId, "Player2", "conn2");

        // Act
        var game = _gameManager.GetGameByConnection("conn1");

        // Assert
        Assert.NotNull(game);
        Assert.Equal(gameId, game.GameId);
    }

    [Fact]
    public void GetGame_ShouldReturnNullForNonExistentGame()
    {
        // Act
        var game = _gameManager.GetGame("NONEXISTENT");

        // Assert
        Assert.Null(game);
    }
}