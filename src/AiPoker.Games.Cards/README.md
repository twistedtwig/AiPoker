# AiPoker.Games.Cards

Playing cards shared by card games.

- `Card`: `Rank` + `Suit`, written as two characters (`As`, `Td`, `7c`) in text and JSON.
- `Deck.CreateStandard()` / `Deck.CreateShuffled(IShuffler)`.
- `CryptographicShuffler`: a Fisher–Yates shuffle using `RandomNumberGenerator`, so card order can't be predicted. Tests swap in a stacked shuffler to script exact hands.
- `HandEvaluator.Evaluate(cards)`: the best five-card hand from 5–7 cards.
  - Returns a `HandValue` with a category, tie-break ranks, the five cards used, a human description ("Full house, Kings full of Twos") and a single comparable `Score`.
  - Handles the A-2-3-4-5 straight and kickers.
