namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオンの位置の通知を受け取る処理。
    ///     <para> ref struct の DTO は Action の型引数にできないため、専用のデリゲートを使う。 </para>
    /// </summary>
    /// <param name="dto"> 通知の内容。 </param>
    public delegate void CharacterPositionHandler(in CharacterPositionDto dto);
}
