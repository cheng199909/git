// filtering_algorithm.c
#include "filtering_algorithm.h"
#include <math.h>
#include "public.h"   // 引入 g_filter_kalman_q, g_filter_kalman_r

/*** 中位值滤波法 ***/
float midian_flitering(float *raw_data, unsigned int size)
{
    unsigned int i, j;
    float temp;
    for (j = 0; j < size - 1; j++) {
        for (i = 0; i < size - j - 1; i++) {
            if (raw_data[i] > raw_data[i + 1]) {
                temp = raw_data[i];
                raw_data[i] = raw_data[i + 1];
                raw_data[i + 1] = temp;
            }
        }
    }
    return raw_data[(size - 1) / 2];
}

/*** 卡尔曼滤波器（使用全局 Q/R） ***/
float KalmanFilter(float inData)
{
    static float prevData = 0;
    static float p = 10.0;
    float kGain;
    float r;

    r = g_filter_kalman_r;
    if (r < 0.001f)
    {
        r = 0.001f;
    }
    p = p + g_filter_kalman_q;
    kGain = p / (p + r);
    inData = prevData + kGain * (inData - prevData);
    p = (1 - kGain) * p;
    prevData = inData;
    return inData;
}

/* ---------- 精准档：跳/累积和跟随，稳定后取窗内中间几个平均 ---------- */
/* thr = 累积和门槛 h。差>g_filter_dz_jump 当拍跟随（含大于 2）。差<g_filter_dz_band 进窗 */
#define DZ_CAP        21
#define DZ_K_PPM      0.15f

static uint8_t s_dz_has;
static uint8_t s_dz_n;
static uint8_t s_dz_wr;
static uint8_t s_dz_cap;
static float s_dz_y;
static float s_dz_in;
static float s_dz_sp;
static float s_dz_sm;
static float s_dz_buf[DZ_CAP];

static uint8_t dz_win(void)
{
    uint8_t n;

    n = g_filter_dz_n;
    if (n < 3U)
    {
        n = 3U;
    }
    if (n > DZ_CAP)
    {
        n = DZ_CAP;
    }
    return n;
}

static void dz_sync_cap(void)
{
    uint8_t n;

    n = dz_win();
    if (s_dz_cap != n)
    {
        s_dz_n = 0U;
        s_dz_wr = 0U;
        s_dz_cap = n;
    }
}

static float dz_jump_ppm(void)
{
    float j;

    j = g_filter_dz_jump;
    if (j < 0.5f)
    {
        j = 0.5f;
    }
    if (j > 5.0f)
    {
        j = 5.0f;
    }
    return j;
}

static float dz_band_ppm(void)
{
    float b;
    float j;

    b = g_filter_dz_band;
    j = dz_jump_ppm();
    if (b < 0.1f)
    {
        b = 0.1f;
    }
    if (b > 1.0f)
    {
        b = 1.0f;
    }
    if (b >= j)
    {
        b = j * 0.5f;
    }
    return b;
}

static void dz_clear_sum(void)
{
    s_dz_sp = 0.0f;
    s_dz_sm = 0.0f;
}

static void dz_clear_buf(void)
{
    s_dz_n = 0U;
    s_dz_wr = 0U;
}

void DeadzoneLockReset(void)
{
    s_dz_has = 0U;
    s_dz_cap = 0U;
    s_dz_y = 0.0f;
    s_dz_in = 0.0f;
    dz_clear_sum();
    dz_clear_buf();
}

static void dz_push(float v)
{
    dz_sync_cap();
    s_dz_buf[s_dz_wr] = v;
    s_dz_wr = (uint8_t)((s_dz_wr + 1U) % s_dz_cap);
    if (s_dz_n < s_dz_cap)
    {
        s_dz_n++;
    }
}

static void dz_follow(float raw)
{
    dz_clear_buf();
    dz_clear_sum();
    s_dz_y = raw;
}

/* 不满 5 个：有几个平均几个。奇数窗取中间 5 个；偶数窗取中间 4 个，两边丢掉一样多。 */
static uint8_t dz_center_k(uint8_t n)
{
    if (n <= 4U)
    {
        return n;
    }
    if ((n & 1U) == 0U)
    {
        return 4U;
    }
    return 5U;
}

static float dz_window_value(void)
{
    float snap[DZ_CAP];
    float sum;
    float swap;
    uint8_t i;
    uint8_t j;
    uint8_t start;
    uint8_t k;
    uint8_t from;

    if (s_dz_n == 0U)
    {
        return s_dz_y;
    }
    dz_sync_cap();
    if ((s_dz_n == 0U) || (s_dz_cap == 0U))
    {
        return s_dz_y;
    }
    start = (s_dz_n < s_dz_cap) ? 0U : s_dz_wr;
    for (i = 0U; i < s_dz_n; i++)
    {
        snap[i] = s_dz_buf[(start + i) % s_dz_cap];
    }
    if (s_dz_n == 1U)
    {
        return snap[0];
    }
    for (j = 0U; j + 1U < s_dz_n; j++)
    {
        for (i = 0U; i + 1U < s_dz_n - j; i++)
        {
            if (snap[i] > snap[i + 1U])
            {
                swap = snap[i];
                snap[i] = snap[i + 1U];
                snap[i + 1U] = swap;
            }
        }
    }
    k = dz_center_k(s_dz_n);
    from = (uint8_t)((s_dz_n - k) / 2U);
    sum = 0.0f;
    for (i = 0U; i < k; i++)
    {
        sum += snap[from + i];
    }
    return sum / (float)k;
}

static void dz_seed(float raw)
{
    dz_clear_buf();
    if (fabsf(raw - s_dz_y) <= dz_band_ppm())
    {
        if (fabsf(raw - s_dz_y) > 0.0001f)
        {
            dz_push(s_dz_y);
        }
    }
    dz_push(raw);
    s_dz_y = dz_window_value();
}

float DeadzoneLockFilter(float raw, float thr, uint8_t need)
{
    float h;
    float d;

    (void)need;
    h = thr;
    if (h < 0.2f)
    {
        h = 0.2f;
    }
    if (h > 1.0f)
    {
        h = 1.0f;
    }

    if (s_dz_has == 0U)
    {
        s_dz_has = 1U;
        s_dz_in = raw;
        dz_follow(raw);
        dz_push(raw);
        return s_dz_y;
    }

    /* 与上一笔送入值完全相同：不进窗，不累加 */
    if (fabsf(raw - s_dz_in) == 0.0f)
    {
        return s_dz_y;
    }
    s_dz_in = raw;

    d = raw - s_dz_y;
    /* 大于跳变门槛当拍跟随，含大于 2 ppm */
    if (fabsf(d) > dz_jump_ppm())
    {
        dz_follow(raw);
        return s_dz_y;
    }

    s_dz_sp += d - DZ_K_PPM;
    if (s_dz_sp < 0.0f)
    {
        s_dz_sp = 0.0f;
    }
    s_dz_sm += d + DZ_K_PPM;
    if (s_dz_sm > 0.0f)
    {
        s_dz_sm = 0.0f;
    }
    if ((s_dz_sp > h) || (s_dz_sm < -h))
    {
        dz_follow(raw);
        return s_dz_y;
    }

    if (fabsf(d) < dz_band_ppm())
    {
        if (s_dz_n == 0U)
        {
            dz_seed(raw);
        }
        else
        {
            dz_push(raw);
            s_dz_y = dz_window_value();
        }
    }
    return s_dz_y;
}
