using System.Text.Json;
using Chess.Library.Games.Standard;

var chessGame = new StandardChessGame("Bod", "Wood");
await chessGame.Play();

