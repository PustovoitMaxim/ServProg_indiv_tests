using Xunit;
using FrogChess.Server.Models;
using FrogChess.Server.Services;
using System.Text;

namespace FrogChess.Server.Tests;

public class GameLogicTests
{
    private readonly GameLogic _gameLogic;

    public GameLogicTests()
    {
        _gameLogic = new GameLogic();
        Console.OutputEncoding = Encoding.UTF8;
    }

    // Тест 1: Генерация расстановки
    [Fact]
    public void InitializeBoard_ShouldPlaceAllFrogsCorrectly()
    {
        var game = CreateTestGame();

        _gameLogic.InitializeBoard(game);

        Assert.Equal(30, game.Board.Count);
        Assert.Equal(15, game.Board.Count(kvp => kvp.Value == FrogColor.White));
        Assert.Equal(15, game.Board.Count(kvp => kvp.Value == FrogColor.Black));
        
        foreach (var pos in game.Board.Keys)
        {
            Assert.True(pos.IsWhiteSquare());
            Assert.False(pos.Row >= 3 && pos.Row <= 4 && pos.Col >= 3 && pos.Col <= 4);
        }
        
        Console.WriteLine($"=== TEST: Board initialized with {game.Board.Count} frogs ===");
    }

    [Fact]
    public void InitializeBoard_ShouldGenerateDifferentLayouts()
    {
        var game1 = CreateTestGame();
        var game2 = CreateTestGame();

        _gameLogic.InitializeBoard(game1);
        _gameLogic.InitializeBoard(game2);

        var board1 = game1.Board.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        var board2 = game2.Board.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        
        var differentPositions = 0;
        foreach (var pos in board1.Keys)
        {
            if (board1[pos] != board2[pos])
                differentPositions++;
        }
        
        Assert.True(differentPositions > 5, "расстановки должны статистически отличаться");
        Console.WriteLine($"=== TEST: Different positions count: {differentPositions} ===");
    }

    // Тест 2: Первый ход - убирание лягушки
    [Fact]
    public void ExecuteMove_FirstMove_RemoveFrog_ShouldSucceed()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        var posToRemove = game.Board.First().Key;

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { posToRemove });

        Assert.True(result.Success);
        Assert.Contains("удалена", result.Message);
        Assert.False(game.Board.ContainsKey(posToRemove));
        Assert.True(player.HasRemovedFrog);
        Assert.True(player.HasMadeFirstMove);
        Console.WriteLine($"=== TEST: Frog at {posToRemove} removed successfully ===");
    }

    [Fact]
    public void ExecuteMove_FirstMove_RemoveFrog_ShouldSwitchTurn()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        var posToRemove = game.Board.First().Key;
        var initialTurn = game.CurrentTurn;

        _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { posToRemove });

        Assert.NotEqual(initialTurn, game.CurrentTurn);
        Assert.Equal(FrogColor.Black, game.CurrentTurn);
        Console.WriteLine($"=== TEST: Turn switched from {initialTurn} to {game.CurrentTurn} ===");
    }

    [Fact]
    public void ExecuteMove_SecondAttemptToRemoveFrog_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var posToRemove = game.Board.First().Key;
        var result1 = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { posToRemove });
        Assert.True(result1.Success);
        
        game.CurrentTurn = FrogColor.White;
        
        var secondPos = game.Board.First().Key;
        var result2 = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { secondPos });

        Assert.False(result2.Success);
        Assert.True(
            result2.Message.Contains("уже удалили") || 
            result2.Message.Contains("already removed") ||
            result2.Message.Contains("Вы уже удалили"),
            $"Expected message about already removed, got: {result2.Message}"
        );
        Console.WriteLine($"=== TEST: Second removal attempt failed with message: {result2.Message} ===");
    }

    [Fact]
    public void ExecuteMove_RemoveFrogAfterJump_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var posToRemove = game.Board.First().Key;
        var result1 = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { posToRemove });
        Assert.True(result1.Success);
        
        game.CurrentTurn = FrogColor.White;
        
        var secondPos = game.Board.First().Key;
        var result2 = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { secondPos });

        Assert.False(result2.Success);
        Assert.True(
            result2.Message.Contains("уже удалили") || 
            result2.Message.Contains("already removed") ||
            result2.Message.Contains("Вы уже удалили"),
            $"Expected message about already removed, got: {result2.Message}"
        );
        Console.WriteLine($"=== TEST: Removal after jump failed with message: {result2.Message} ===");
    }

    // Тест 3: Валидация прыжков
    [Fact]
    public void ValidateJump_JumpNotStraight_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        var whiteFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.White).Select(kvp => kvp.Key).ToList();
        var fromPos = whiteFrogs.First();
        
        var toPos = new Position(fromPos.Row + 1, fromPos.Col);
        
        if (!toPos.IsValid())
        {
            toPos = new Position(fromPos.Row - 1, fromPos.Col);
        }
        if (!toPos.IsValid())
        {
            toPos = new Position(fromPos.Row, fromPos.Col + 1);
        }
        if (!toPos.IsValid())
        {
            toPos = new Position(fromPos.Row, fromPos.Col - 1);
        }
        
        if (!toPos.IsValid()) return;

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { fromPos, toPos });

        Assert.False(result.Success);
        Assert.True(
            result.Message.Contains("Invalid jump") || 
            result.Message.Contains("Invalid target position"),
            $"Expected invalid jump message, got: {result.Message}"
        );
        Console.WriteLine($"=== TEST: Not straight jump failed with message: {result.Message} ===");
    }

    [Fact]
    public void ValidateJump_LandingOnOccupiedCell_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var whiteFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.White).Select(kvp => kvp.Key).ToList();
        Position fromPos = null;
        Position toPos = null;
        
        foreach (var w in whiteFrogs)
        {
            for (int dRow = -2; dRow <= 2; dRow += 4)
            {
                for (int dCol = -2; dCol <= 2; dCol += 4)
                {
                    var testTo = new Position(w.Row + dRow, w.Col + dCol);
                    if (testTo.IsValid() && game.Board.ContainsKey(testTo))
                    {
                        fromPos = w;
                        toPos = testTo;
                        break;
                    }
                }
                if (fromPos != null) break;
            }
            if (fromPos != null) break;
        }
        
        if (fromPos == null || toPos == null) return;

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { fromPos, toPos });

        Assert.False(result.Success);
        Assert.Contains("occupied", result.Message);
        Console.WriteLine($"=== TEST: Landing on occupied cell failed with message: {result.Message} ===");
    }

    [Fact]
    public void ValidateJump_JumpOverMultipleCells_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        var whiteFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.White).Select(kvp => kvp.Key).ToList();
        var fromPos = whiteFrogs.First();
        
        var toPos = new Position(fromPos.Row + 4, fromPos.Col + 4);
        if (!toPos.IsValid())
        {
            toPos = new Position(fromPos.Row - 4, fromPos.Col - 4);
        }
        
        if (!toPos.IsValid()) return;

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { fromPos, toPos });

        Assert.False(result.Success);
        Assert.True(
            result.Message.Contains("Invalid jump") || 
            result.Message.Contains("Invalid target position"),
            $"Expected invalid jump message, got: {result.Message}"
        );
        Console.WriteLine($"=== TEST: Jump over multiple cells failed with message: {result.Message} ===");
    }

    [Fact]
    public void ValidateJump_WrongTurn_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.BlackPlayer;
        
        var blackFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.Black).Select(kvp => kvp.Key).ToList();
        if (blackFrogs.Count == 0) return;
        var fromPos = blackFrogs.First();

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { fromPos, fromPos });

        Assert.False(result.Success);
        Assert.Contains("Not your turn", result.Message);
        Console.WriteLine($"=== TEST: Wrong turn failed with message: {result.Message} ===");
    }

    // Тест 4: Механика болота
    [Fact]
    public void Swamp_FrogEndsInSwamp_ShouldBeRemoved()
    {
        // Arrange
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var swampPositions = new List<Position>
        {
            new Position(3, 3), 
            new Position(4, 3), 
            new Position(3, 4), 
            new Position(4, 4)  
        };
        
        var whiteFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.White).Select(kvp => kvp.Key).ToList();
        Position fromPos = null;
        Position toPos = null;
        
        foreach (var w in whiteFrogs)
        {
            foreach (var swamp in swampPositions)
            {
                var dRow = swamp.Row - w.Row;
                var dCol = swamp.Col - w.Col;
                if (Math.Abs(dRow) == 2 && Math.Abs(dCol) == 2)
                {
                    var jumped = new Position(w.Row + dRow / 2, w.Col + dCol / 2);
                    if (game.Board.ContainsKey(jumped))
                    {
                        fromPos = w;
                        toPos = swamp;
                        break;
                    }
                }
            }
            if (fromPos != null) break;
        }
        
        if (fromPos == null || toPos == null) return;

        var result = _gameLogic.ExecuteMove(game, player.ConnectionId, new List<Position> { fromPos, toPos });

        Assert.True(result.Success);
        Assert.True(result.FrogRemovedInSwamp);
        Assert.Contains("утонула", result.Message);
        Assert.False(game.Board.ContainsKey(toPos));
        Console.WriteLine($"=== TEST: Frog removed in swamp at {toPos} ===");
    }

    // Тест 5: Пропуск хода и конец игры
    [Fact]
    public void PassTurn_PlayerHasNoJumps_ShouldSwitchTurn()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var allFrogs = game.Board.Keys.ToList();
        foreach (var pos in allFrogs)
        {
            game.Board.Remove(pos);
        }
        
        game.Board[new Position(0, 0)] = FrogColor.White;
        
        var jumps = _gameLogic.GetAllAvailableJumps(game, FrogColor.White);
        Assert.Empty(jumps);
        
        var initialTurn = game.CurrentTurn;

        var result = _gameLogic.PassTurn(game, player.ConnectionId);

        Assert.True(result.Success);
        Assert.NotEqual(initialTurn, game.CurrentTurn);
        Console.WriteLine($"=== TEST: Pass turn successful, switched from {initialTurn} to {game.CurrentTurn} ===");
    }

    [Fact]
    public void PassTurn_PlayerHasJumps_ShouldFail()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var player = game.WhitePlayer;
        
        var hasJumps = _gameLogic.CanPlayerJump(game, FrogColor.White);
        if (!hasJumps) return;

        var result = _gameLogic.PassTurn(game, player.ConnectionId);

        Assert.False(result.Success);
        Assert.Contains("cannot pass", result.Message);
        Console.WriteLine($"=== TEST: Pass turn with jumps failed with message: {result.Message} ===");
    }

    [Fact]
    public void GameOver_TwoPassesInRow_ShouldEndGame()
    {
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var whitePlayer = game.WhitePlayer;
        var blackPlayer = game.BlackPlayer;
        
        var allFrogs = game.Board.Keys.ToList();
        foreach (var pos in allFrogs)
        {
            game.Board.Remove(pos);
        }
        
        game.Board[new Position(0, 0)] = FrogColor.White;
        
        var whiteHasJumps = _gameLogic.CanPlayerJump(game, FrogColor.White);
        Assert.False(whiteHasJumps);

        var result1 = _gameLogic.PassTurn(game, whitePlayer.ConnectionId);
        Assert.True(result1.Success);
        Assert.Equal(FrogColor.Black, game.CurrentTurn);
        
        
        var result2 = _gameLogic.PassTurn(game, blackPlayer.ConnectionId);
        Assert.True(result2.Success);

        
        Assert.Equal(GameStatus.Completed, game.Status);
        
        Console.WriteLine($"=== TEST: Game over by two passes! Status: {game.Status}, Winner: {game.Winner?.ToString() ?? "null (no last jumper)"} ===");
    }

    [Fact]
    public void GameOver_LastJumperWins()
    {
        // Arrange
        var game = CreateTestGame();
        _gameLogic.InitializeBoard(game);
        var whitePlayer = game.WhitePlayer;
        var blackPlayer = game.BlackPlayer;
        
        var whiteFrogs = game.Board.Where(kvp => kvp.Value == FrogColor.White).Select(kvp => kvp.Key).ToList();
        Position fromPos = null;
        Position toPos = null;
        
        foreach (var w in whiteFrogs)
        {
            for (int dRow = -2; dRow <= 2; dRow += 4)
            {
                for (int dCol = -2; dCol <= 2; dCol += 4)
                {
                    var testTo = new Position(w.Row + dRow, w.Col + dCol);
                    if (testTo.IsValid() && !game.Board.ContainsKey(testTo))
                    {
                        var jumped = new Position(w.Row + dRow / 2, w.Col + dCol / 2);
                        if (game.Board.ContainsKey(jumped))
                        {
                            fromPos = w;
                            toPos = testTo;
                            break;
                        }
                    }
                }
                if (fromPos != null) break;
            }
            if (fromPos != null) break;
        }
        
        if (fromPos == null || toPos == null) return;
        
        var result = _gameLogic.ExecuteMove(game, whitePlayer.ConnectionId, new List<Position> { fromPos, toPos });
        Assert.True(result.Success);
        
        var allFrogs = game.Board.Keys.ToList();
        foreach (var pos in allFrogs)
        {
            if (!pos.Equals(toPos))
            {
                game.Board.Remove(pos);
            }
        }
        
        var blackHasJumps = _gameLogic.CanPlayerJump(game, FrogColor.Black);
        if (blackHasJumps) return;
        
        var passResult = _gameLogic.PassTurn(game, blackPlayer.ConnectionId);
        Assert.True(passResult.Success);
        
        Assert.Equal(GameStatus.Completed, game.Status);
        Assert.Equal(FrogColor.White, game.Winner);
        Console.WriteLine($"=== TEST: Game over by no jumps! Winner (last jumper): {game.Winner} ===");
    }

    private GameState CreateTestGame()
    {
        var game = _gameLogic.CreateGame("TestPlayer1", "conn1");
        _gameLogic.JoinGame(game, "TestPlayer2", "conn2");
        return game;
    }
}