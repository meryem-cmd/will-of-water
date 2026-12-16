// CRC card: IBreakable. Anything the stream can wear away with Erode.
public interface IBreakable
{
    bool IsIntact { get; }
    float Integrity01 { get; }          // 1 = fresh, 0 = gone (for crack and dust effects)
    void Erode(float deltaTime);
    void ResetState();                  // called when the segment goes back to the pool
}
