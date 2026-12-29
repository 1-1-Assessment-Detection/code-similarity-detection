namespace CodeSimilarity.AIHarness;

public enum AiCallOutcome { Ok, Busy, OtherError }

/// <summary>
/// Giới hạn số lượt gọi AI cùng lúc và tự điều chỉnh: AI báo bận thì giảm một nửa, chạy ổn thì tăng dần từng lượt
/// cho tới mức tối đa. Ai đến trước được gọi trước.
/// </summary>
/// <param name="max">Mức ban đầu, cũng là mức cao nhất.</param>
public sealed class AiCallGate(int max)
{
    /// <summary>Số lượt gọi thành công cần có để tăng thêm một lượt cùng lúc.</summary>
    public const int SuccessesToGrow = 10;

    private readonly Lock _lock = new();
    private readonly Queue<TaskCompletionSource<int>> _waiting = new();
    private readonly int _max = max;
    private int _limit = max;
    private int _running;
    private int _successes;
    private int _round; // tăng mỗi lần giảm mức

    /// <summary>Số lượt được gọi cùng lúc hiện tại.</summary>
    public int Limit { get { lock (_lock) return _limit; } }

    /// <summary>Gọi khi AI báo bận (kể cả lúc đã ở mức thấp nhất) hoặc khi tăng mức: (mức cũ, mức mới). Dùng để ghi log.</summary>
    public Action<int, int>? LimitChanged { get; set; }

    /// <summary>Chờ tới lượt. Gọi xong phải trả chỗ bằng <see cref="Exit"/> với số vừa nhận được.</summary>
    public async Task<int> EnterAsync(CancellationToken cancellationToken = default)
    {
        TaskCompletionSource<int> turn;
        lock (_lock)
        {
            if (_running < _limit) // còn chỗ thì nhận ngay, không cần xếp hàng
            {
                _running++;
                return _round;
            }
            turn = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiting.Enqueue(turn);
        }
        using var _ = cancellationToken.Register(() => turn.TrySetCanceled(cancellationToken));
        return await turn.Task;
    }

    public void Exit(int round, AiCallOutcome outcome)
    {
        (int From, int To)? change = null;
        lock (_lock)
        {
            var before = _limit;
            _running--;
            // Lượt gọi từ trước lần giảm gần nhất không tính: nhiều lượt cùng bị báo bận chỉ là một lần quá tải
            if (round == _round)
            {
                if (outcome == AiCallOutcome.Busy)  
                {
                    // giảm số chổ cùng lúc xuống một nửa, nhưng không dưới 1
                    _limit = Math.Max(1, _limit / 2);
                    _successes = 0;
                    _round++;
                    change = (before, _limit);
                }
                else if (outcome == AiCallOutcome.Ok && _limit < _max && ++_successes >= SuccessesToGrow) 
                // tăng số chỗ cùng lúc lên 1, nhưng không quá mức tối đa là _max, và phải có SuccessesToGrow lượt thành công liên tiếp
                {
                    _limit++;
                    _successes = 0;
                    change = (before, _limit);
                }
            }
            // Lượt chờ đã bị hủy thì bỏ qua, không tính là đang chạy
            while (_running < _limit && _waiting.TryDequeue(out var turn))
                if (turn.TrySetResult(_round)) _running++;
        }
        if (change is { } c) LimitChanged?.Invoke(c.From, c.To);
    }
}
