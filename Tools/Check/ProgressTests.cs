using System;
using System.Collections.Generic;
using System.Text.Json;
using FerryPop;

internal static class ProgressTests
{
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    private static void Expect(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Campaign progress: " + message);
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException("Campaign progress accepted invalid settings.");
    }

    private static BoosterStock Empty() => new BoosterStock { undo = 0, shuffle = 0, reserve = 0, magnet = 0 };

    private static LevelData Board() =>
        new LevelData { id = 1, title = "Rewards", rows = new[] { "RRRBBB" }, trayCapacity = 3 };

    private static (int, int, int, int) Balance(BoosterStock s) => (s.undo, s.shuffle, s.reserve, s.magnet);

    private static CampaignProgress Reload(BoosterStock initial, CampaignProgress current)
    {
        var json = JsonSerializer.Serialize(current.Snapshot(), Json);
        return new CampaignProgress(initial, JsonSerializer.Deserialize<CampaignSave>(json, Json));
    }

    public static void Run()
    {
        CheckSettings();
        CheckReceipts();
        CheckLosses();
        CheckCustomAssistance();
        Console.WriteLine("PASS  First clears, saves, stock limits, assistance milestones and duplicate losses");
    }

    private static void CheckSettings()
    {
        var legacy = JsonSerializer.Deserialize<LevelData>(
            @"{""id"":1,""title"":""Old"",""rows"":[""RRR""]}", Json);
        legacy.Validate();
        Expect(legacy.firstClearRewards.Empty, "Legacy level gained an unconfigured prize.");
        var stock = JsonSerializer.Deserialize<BoosterStock>(@"{""undo"":0}", Json);
        stock.Validate();
        Expect(stock.undo == 0 && stock.assistance != null, "Legacy stock lost its explicit zero.");
        foreach (var invalid in new[]
        {
            new LossAssistance { hintAt = 0 }, new LossAssistance { firstAt = 2 },
            new LossAssistance { secondAt = 3 }, new LossAssistance { secondAt = 100 },
            new LossAssistance { firstReward = null }, new LossAssistance { secondReward = null },
            new LossAssistance { firstReward = new BoosterReward { shuffle = -1 } },
            new LossAssistance { secondReward = new BoosterReward { reserve = 100 } }
        })
            Reject(new BoosterStock { assistance = invalid }.Validate);
        var level = Board();
        level.firstClearRewards.magnet = 100;
        Reject(level.Validate);
        Reject(new BoosterStock { assistance = null }.Validate);
    }

    private static void CheckReceipts()
    {
        var initial = new BoosterStock { undo = 1, shuffle = 99, reserve = 0, magnet = 0 };
        var progress = new CampaignProgress(initial);
        progress.Begin("pier");
        var board = new Puzzle(Board(), progress.Stock);
        Expect(board.TryMove(0, out _) && board.Undo() && board.TryMove(1, out _) && !board.Undo() &&
            progress.Stock.undo == 0 && initial.undo == 1, "Undo overspent or changed starting values.");
        progress = Reload(initial, progress);
        Expect(progress.Stock.undo == 0 && !progress.Cleared("pier"), "Reload refunded an undo.");
        progress.Begin("pier");
        Reject(() => progress.Win(new BoosterReward { magnet = -1 }));
        Expect(!progress.Cleared("pier") && progress.Stock.magnet == 0, "Rejected reward consumed the receipt.");
        var reward = new BoosterReward { shuffle = 99, reserve = 2, magnet = 1 };
        var receipt = progress.Win(reward);
        Expect(receipt?.shuffle == 99 && receipt.reserve == 2 && receipt.magnet == 1 &&
            progress.Cleared("pier") && progress.Win(reward) == null, "Missing or duplicate first clear.");
        receipt.shuffle = 0;
        Expect(reward.shuffle == 99 && Balance(progress.Stock) == (0, 198, 2, 1), "Receipt changed the payout.");
        progress = Reload(initial, progress);
        progress.Begin("pier");
        Expect(progress.Cleared("pier") && progress.Win(new BoosterReward { undo = 2 }) == null &&
            Balance(progress.Stock) == (0, 198, 2, 1), "Replay after reload granted another prize.");
        var next = new Puzzle(Board(), progress.Stock);
        Expect(next.Clone().ShuffleLeft == 198 && next.TryShuffle(new Random(4)) && next.ShuffleLeft == 197,
            "Earned balance above the design limit was capped or unusable.");
        progress.Begin("trophy");
        Expect(progress.Win(null) == null && progress.Cleared("trophy") && progress.Win(reward) == null,
            "A stage without boosters did not record its first clear.");
        var reduced = new CampaignProgress(Empty(), new CampaignSave { undoDelta = -4 });
        Expect(reduced.Stock.undo == 0, "Lowering the configured stock made a balance negative.");
    }

    private static void CheckLosses()
    {
        var initial = Empty();
        var progress = new CampaignProgress(initial);
        progress.Begin("pier");
        Expect(progress.Lose() == null && progress.Lose() == null && progress.Losses == 1 &&
            !progress.HintPending, "Redrawing a loss advanced the streak.");
        progress.Begin("pier");
        Expect(progress.Lose() == null && progress.HintPending, "Second loss did not schedule a hint.");
        progress = Reload(initial, progress);
        Expect(!progress.Begin("bridge") && progress.Losses == 0 && progress.Lose() == null,
            "Another stage inherited the streak or hint.");
        Expect(progress.Begin("pier") && !progress.HintPending && progress.Losses == 2,
            "A pending hint did not survive the save or stage switch.");
        var board = new Puzzle(Board(), progress.Stock);
        foreach (int i in new[] { 0, 1, 3 }) Expect(board.TryMove(i, out _), "Invalid rescue setup.");
        Expect(board.Status == GameStatus.Lost && progress.Lose()?.undo == 1 && board.CanUndo,
            "Third loss did not grant an immediately usable undo.");
        Expect(board.Undo() && board.TryMove(4, out _) && board.Status == GameStatus.Lost &&
            progress.Lose() == null && progress.Stock.Empty && progress.Losses == 3,
            "A rescue followed by another loss in the same attempt paid twice.");
        progress = Reload(initial, progress);
        Expect(!progress.Begin("pier") && progress.Lose() == null && progress.Losses == 4,
            "Reload replayed the hint or first reward.");
        progress.Begin("pier");
        Expect(progress.Lose()?.reserve == 1 && progress.Stock.reserve == 1, "Fifth loss missed its reward.");
        var retry = new Puzzle(Board(), progress.Stock);
        Expect(retry.TryMove(0, out _) && retry.TryReserve(out _) && progress.Stock.Empty,
            "Emergency reserve was not spendable.");
        progress.Begin("pier");
        Expect(progress.Lose() == null && progress.Win(new BoosterReward()) == null && progress.Losses == 0,
            "Milestone repeated or a win failed to clear the streak.");
        progress.Begin("bridge");
        Expect(progress.Losses == 1 && progress.Win(null) == null, "Clearing another level lost bridge progress.");
        progress = Reload(initial, progress);
        for (int i = 0; i < 6; i++)
            Expect(!progress.Begin("bridge") && progress.Lose() == null && progress.Stock.Empty &&
                progress.Losses == 0, "A cleared level can be farmed for assistance.");
    }

    private static void CheckCustomAssistance()
    {
        var initial = Empty();
        initial.assistance = new LossAssistance
        {
            enabled = false, hintAt = 1, firstAt = 2, secondAt = 4,
            firstReward = new BoosterReward { magnet = 1 },
            secondReward = new BoosterReward { shuffle = 2, reserve = 3 }
        };
        var progress = new CampaignProgress(initial);
        for (int i = 0; i < 5; i++)
            Expect(!progress.Begin("bay") && progress.Lose() == null && progress.Losses == 0 &&
                !progress.HintPending, "Disabled assistance advanced a milestone.");
        initial.assistance.enabled = true;
        progress = Reload(initial, progress);
        progress.Begin("bay");
        Expect(progress.Lose() == null && progress.Begin("bay") && progress.Lose()?.magnet == 1,
            "Edited threshold or prize was ignored.");
        progress.Begin("bay");
        Expect(progress.Lose() == null && progress.Losses == 2, "A stocked loss counted toward assistance.");
        var board = new Puzzle(Board(), progress.Stock);
        Expect(board.TryMove(0, out _) && board.TryMagnet(out _) && progress.Stock.Empty, "Cannot use gifted magnet.");
        progress.Begin("bay");
        Expect(progress.Lose() == null && !progress.Begin("bay"), "First milestone repeated.");
        var prize = progress.Lose();
        Expect(prize?.shuffle == 2 && prize.reserve == 3 && Balance(progress.Stock) == (0, 2, 3, 0),
            "Custom multi-type loss reward did not land.");
    }

    // Use the designer's actual reward values, including zero, on two full runs.
    public static void CheckCampaign(IReadOnlyDictionary<int, LevelData> levels, int budget, BoosterStock initial)
    {
        var progress = new CampaignProgress(initial);
        var expected = initial.Copy();
        for (int pass = 0; pass < 2; pass++)
        for (int id = 1; id <= 5; id++)
        {
            var level = levels[id];
            string key = $"stage-{id}";
            progress.Begin(key);
            var board = new Puzzle(level, progress.Stock);
            var route = Solver.Solve(board, budget).Moves;
            Expect(route != null, $"No solution on stage {id}.");
            foreach (int move in route) Expect(board.TryMove(move, out _), $"Illegal solver step on stage {id}.");
            Expect(board.Status == GameStatus.Won && Balance(progress.Stock) == Balance(expected),
                $"Solver run changed the wallet on stage {id}.");
            var reward = level.firstClearRewards ?? new BoosterReward();
            var receipt = progress.Win(reward);
            if (pass == 0)
            {
                expected.undo += reward.undo;
                expected.shuffle += reward.shuffle;
                expected.reserve += reward.reserve;
                expected.magnet += reward.magnet;
            }
            progress = Reload(initial, progress);
            Expect((receipt != null) == (pass == 0 && !reward.Empty) && progress.Cleared(key) &&
                Balance(progress.Stock) == Balance(expected), $"Wrong first-clear balance on stage {id}, pass {pass}.");
        }
        Console.WriteLine($"PASS  Campaign 01–05 twice with reloads, final stock {Balance(progress.Stock)}");
    }
}
