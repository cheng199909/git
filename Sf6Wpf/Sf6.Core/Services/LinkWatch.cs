using System;

namespace ModbusASCIIClient.Services
{
    // ==================== 区域：类型定义 ====================

    public enum t_LinkPhase
    {
        Idle = 0,
        Ok = 1,
        Dropped = 2,
        Retrying = 3,
        GaveUp = 4
    }

    public sealed class t_LinkWatch
    {
        public t_LinkPhase Phase;
        public int FailCnt;
        public int RetryCnt;
        public DateTime NextTry = DateTime.MinValue;
        public const int FailLimit = 3;
        public const int MaxRetry = 5;
        public const int RetryMs = 1500;
        public const int CoolMs = 10000;
    }

    // ==================== 区域：掉线重连状态机 ====================
    /* Idle→Ok→Dropped→Retrying；超次 GaveUp，避免死循环占口。 */
    public static class LinkWatch
    {
        #region 对外方法 Lw_

        public static void Lw_Reset(t_LinkWatch w)
        {
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    w.Phase = t_LinkPhase.Idle;
                    w.FailCnt = 0;
                    w.RetryCnt = 0;
                    w.NextTry = DateTime.MinValue;
                    break;
            }
        }

        public static void Lw_NoteOk(t_LinkWatch w)
        {
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    w.Phase = t_LinkPhase.Ok;
                    w.FailCnt = 0;
                    w.RetryCnt = 0;
                    w.NextTry = DateTime.MinValue;
                    break;
            }
        }

        public static bool Lw_NoteFail(t_LinkWatch w)
        {
            bool drop = false;
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    w.FailCnt++;
                    switch (w.FailCnt >= t_LinkWatch.FailLimit ? 1 : 0)
                    {
                        case 1:
                            w.Phase = t_LinkPhase.Dropped;
                            w.NextTry = DateTime.Now;
                            drop = true;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return drop;
        }

        public static void Lw_MarkDropped(t_LinkWatch w)
        {
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch ((w.Phase == t_LinkPhase.Ok) || (w.Phase == t_LinkPhase.Idle) ? 1 : 0)
                    {
                        case 1:
                            w.Phase = t_LinkPhase.Dropped;
                            w.NextTry = DateTime.Now;
                            break;
                        default:
                            break;
                    }
                    break;
            }
        }

        public static bool Lw_CanRetry(t_LinkWatch w)
        {
            bool can = false;
            DateTime now = DateTime.Now;
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (w.Phase)
                    {
                        case t_LinkPhase.Dropped:
                        case t_LinkPhase.Retrying:
                            can = (now >= w.NextTry) && (w.RetryCnt < t_LinkWatch.MaxRetry);
                            break;
                        case t_LinkPhase.GaveUp:
                            switch (now >= w.NextTry ? 1 : 0)
                            {
                                case 1:
                                    w.RetryCnt = 0;
                                    w.Phase = t_LinkPhase.Dropped;
                                    can = true;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    break;
            }
            return can;
        }

        public static void Lw_BeginRetry(t_LinkWatch w)
        {
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    w.Phase = t_LinkPhase.Retrying;
                    break;
            }
        }

        public static void Lw_NoteRetryOk(t_LinkWatch w)
        {
            Lw_NoteOk(w);
        }

        public static void Lw_NoteRetryFail(t_LinkWatch w)
        {
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    w.RetryCnt++;
                    switch (w.RetryCnt >= t_LinkWatch.MaxRetry ? 1 : 0)
                    {
                        case 1:
                            w.Phase = t_LinkPhase.GaveUp;
                            w.NextTry = DateTime.Now.AddMilliseconds(t_LinkWatch.CoolMs);
                            break;
                        default:
                            w.Phase = t_LinkPhase.Retrying;
                            w.NextTry = DateTime.Now.AddMilliseconds(t_LinkWatch.RetryMs);
                            break;
                    }
                    break;
            }
        }

        public static string Lw_Text(t_LinkWatch w)
        {
            string text = "";
            switch (w == null ? 1 : 0)
            {
                case 1:
                    break;
                default:
                    switch (w.Phase)
                    {
                        case t_LinkPhase.Ok:
                            text = "链路正常";
                            break;
                        case t_LinkPhase.Dropped:
                            text = "已掉线";
                            break;
                        case t_LinkPhase.Retrying:
                            text = "重连中 " + w.RetryCnt + "/" + t_LinkWatch.MaxRetry;
                            break;
                        case t_LinkPhase.GaveUp:
                            text = "已掉线，稍后重试";
                            break;
                        default:
                            text = "";
                            break;
                    }
                    break;
            }
            return text;
        }

        #endregion
    }
}
