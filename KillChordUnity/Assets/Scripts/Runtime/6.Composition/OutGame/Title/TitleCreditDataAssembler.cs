using KillChord.Runtime.Adaptor.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.Adaptor.OutGame.Title;
using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.View.OutGame.Title;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.Title
{
    /// <summary>
    ///     タイトルシーンのクレジット・使用アセット表記のロードと構築を担うクラス。
    /// </summary>
    internal sealed class TitleCreditDataAssembler
    {
        private readonly UnityEngine.Object _logContext;

        /// <summary>
        ///     ログ出力先のコンテキストを受け取って初期化する。
        /// </summary>
        /// <param name="logContext"> ログ出力に使う Unity オブジェクトです。 </param>
        public TitleCreditDataAssembler(UnityEngine.Object logContext)
        {
            _logContext = logContext;
        }

        /// <summary>
        ///     StreamingAssets のクレジット JSON を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 読み込んだリポジトリです。読み込めなかった場合は null です。 </returns>
        public async ValueTask<IMemberRepository> LoadMemberRepositoryAsync(CancellationToken cancellationToken)
        {
            // クレジットが読めなくてもタイトル画面は使えるようにするため、失敗は警告にとどめる。
            try
            {
                return await MemberJsonRepository.LoadAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(TitleCreditDataAssembler)}] クレジット JSON を読み込めなかったため、クレジット画面のメンバー一覧は空になります。{exception.Message}",
                    _logContext);
                return null;
            }
        }

        /// <summary>
        ///     読み込み済みの制作メンバー情報を、クレジット画面へ一覧として反映します。
        /// </summary>
        /// <param name="creditScreenView"> 一覧の反映先となるクレジット画面 View です。 </param>
        /// <param name="memberRepository"> 反映する制作メンバー情報のリポジトリです。 </param>
        public void BuildMemberList(CreditScreenView creditScreenView, IMemberRepository memberRepository)
        {
            if (memberRepository == null)
            {
                return;
            }

            IMemberListPresenter memberListPresenter = new MemberListPresenter(creditScreenView);
            ShowMemberListUseCase showMemberListUseCase = new(memberRepository, memberListPresenter);
            showMemberListUseCase.Execute();
        }

        /// <summary>
        ///     StreamingAssets のサードパーティ素材の表記 JSON を読み込みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> 読み込んだリポジトリです。読み込めなかった場合は null です。 </returns>
        public async ValueTask<IThirdPartyNoticeRepository> LoadThirdPartyNoticeRepositoryAsync(
            CancellationToken cancellationToken)
        {
            // 使用アセットが読めなくてもタイトル画面は使えるようにするため、失敗は警告にとどめる。
            try
            {
                return await ThirdPartyNoticeJsonRepository.LoadAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[{nameof(TitleCreditDataAssembler)}] 使用アセットの JSON を読み込めなかったため、クレジット画面の使用アセット一覧は空になります。{exception.Message}",
                    _logContext);
                return null;
            }
        }

        /// <summary>
        ///     読み込み済みのサードパーティ素材の表記を、クレジット画面の「使用アセット」へ一覧として反映します。
        /// </summary>
        /// <param name="creditScreenView"> 一覧の反映先となるクレジット画面 View です。 </param>
        /// <param name="thirdPartyNoticeRepository"> 反映するサードパーティ素材の表記のリポジトリです。 </param>
        public void BuildThirdPartyNoticeList(
            CreditScreenView creditScreenView,
            IThirdPartyNoticeRepository thirdPartyNoticeRepository)
        {
            if (thirdPartyNoticeRepository == null)
            {
                return;
            }

            IThirdPartyNoticeListPresenter noticeListPresenter = new ThirdPartyNoticeListPresenter(creditScreenView);
            ShowThirdPartyNoticeListUseCase showNoticeListUseCase =
                new(thirdPartyNoticeRepository, noticeListPresenter);
            showNoticeListUseCase.Execute();
        }
    }
}
