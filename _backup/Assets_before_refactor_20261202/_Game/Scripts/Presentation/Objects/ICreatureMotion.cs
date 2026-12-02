namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Diễn hoạt nhân vật không dùng Animator (vd. con ếch diễn bằng code). <see cref="BoardObjectView.PlayAnim"/> gọi vào đây
    /// khi prefab không có Animator, với đúng tên state mà EventPlayer dùng cho ếch (Idle, Run, Leap, Eat…).
    /// </summary>
    public interface ICreatureMotion
    {
        void Play(string state, float fade);
    }
}
