// IInputProvider.cs
public interface IInputProvider
{
    float GetHorizontal();   // -1 left, +1 right, 0 none
    bool GetJumpDown();     // true only on the frame jump is pressed
}