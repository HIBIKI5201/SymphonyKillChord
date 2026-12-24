namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     画面の切り替えの要求を受け取る処理。
    ///     <para> ref struct の DTO は Action の型引数にできないため、専用のデリゲートを使う。 </para>
    /// </summary>
    /// <param name="dto"> 通知の内容。 </param>
    public delegate void ScreenTransitionRequestHandler(in ScreenTransitionRequestDto dto);
}
