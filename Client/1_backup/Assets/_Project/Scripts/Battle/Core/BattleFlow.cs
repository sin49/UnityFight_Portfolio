using System;

public enum BattleResult
{
    None, Win, Lose, TimeOver
}

public sealed class BattleFlow
{
    readonly int waveCount;
    readonly float timeLimit;
    readonly float waveInterval;

    bool waitingNextWave;
    float intervalLeft;
    int shownSecond;

    public BattleFlow(int waveCount, float timeLimit, float waveInterval)
    {
        this.waveCount = waveCount;
        this.timeLimit = timeLimit;
        this.waveInterval = waveInterval;
    }

    public int CurrentWave { get; private set; }
    public float TimeLeft { get; private set; }
    public BattleResult Result { get; private set; }

    public event Action<int> WaveRequested;
    public event Action<int> WaveCleared;
    public event Action<int> SecondsLeftChanged;
    public event Action<BattleResult> Ended;

    public void Start()
    {
        Result = BattleResult.None;
        TimeLeft = timeLimit;
        CurrentWave = 1;
        waitingNextWave = false;
        shownSecond = -1;
        WaveRequested?.Invoke(1);
    }

    public void Tick(float dt, int playersAlive, int enemiesAlive)
    {
        if (Result != BattleResult.None) return;

        TimeLeft -= dt;
        if (TimeLeft <= 0)
        {
            TimeLeft = 0;
            Finish(BattleResult.TimeOver);
            return;
        }

        int second = (int)TimeLeft;
        if (second != shownSecond)
        {
            shownSecond = second;
            SecondsLeftChanged?.Invoke(second);
        }

        if (playersAlive <= 0)
        {
            Finish(BattleResult.Lose);
            return;
        }

        if (waitingNextWave)
        {
            intervalLeft -= dt;
            if (intervalLeft <= 0)
            {
                waitingNextWave = false;
                CurrentWave++;
                WaveRequested?.Invoke(CurrentWave);
            }
            return;
        }

        if (enemiesAlive <= 0)
        {
            if (CurrentWave >= waveCount)
            {
                Finish(BattleResult.Win);
                return;
            }
            waitingNextWave = true;
            intervalLeft = waveInterval;
            WaveCleared?.Invoke(CurrentWave);
        }
    }

    void Finish(BattleResult r)
    {
        Result = r;
        Ended?.Invoke(Result);
    }
}
