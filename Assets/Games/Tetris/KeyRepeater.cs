/// <summary>
/// Turns a held direction into repeated steps: after an initial delay, one step per interval.
/// The step for the first press is applied by the caller.
/// </summary>
public class KeyRepeater
{
    private readonly float _delay;
    private readonly float _interval;
    private float _timer;
    private int _direction;

    public KeyRepeater(float delay, float interval)
    {
        _delay = delay;
        _interval = interval;
    }

    /// <summary>Advances time and returns how many repeat steps are due.</summary>
    public int Update(int direction, float deltaSeconds)
    {
        if (direction != _direction)
        {
            _direction = direction;
            _timer = -_delay;
            return 0;
        }
        if (direction == 0) return 0;

        _timer += deltaSeconds;
        int steps = 0;
        while (_timer >= _interval)
        {
            _timer -= _interval;
            steps++;
        }
        return steps;
    }
}
