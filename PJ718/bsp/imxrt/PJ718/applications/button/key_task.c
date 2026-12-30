#include "multi_button.h"
#include "key.h"
#include "MainTask.h"
#include "i2c_devices.h"
#include "./delay/core_delay.h"
#include "eeprom.h"
#include "parameter.h"
#include "public.h"
#include "board.h"
#include "lvgl_support.h"
#include "IR-SF6.h"

extern void reset_standby_cnt(void);

/* ---- 按键实例 ---- */
static struct button right_btn;
static struct button select_btn;
static struct button left_btn;

/* 长按已处理标志，避免长按事件重复上报 */
static rt_bool_t right_long_pressed = RT_FALSE;
static rt_bool_t mid_long_pressed   = RT_FALSE;
static rt_bool_t left_long_pressed  = RT_FALSE;

/* 右键短按 — 本底/清零切换标志 */
static rt_bool_t clear_bg_gas = RT_TRUE;

/* ---- 按键 IO 读取 ---- */
static uint8_t read_right_pin(void)  { return BTN_RIGHT; }
static uint8_t read_left_pin(void)   { return BTN_LEFT;  }
static uint8_t read_select_pin(void) { return SELECT;     }

static void beep_touch(void)
{
    beep_msg msg = { .id = TOUCH, .user_data = 20 };
    rt_mq_send(get_beep_sem(), &msg, sizeof(beep_msg));
}

/* ---- 统一按键回调 ---- */
void button_callback(void *btn)
{
    struct button *b = (struct button *)btn;

    switch(get_button_event(b))
    {

    /* ===== 短按 ===== */
    case SINGLE_CLICK:
        if(b == &right_btn)
        {
            beep_touch();
            if(clear_bg_gas)
            {
                set_btn_down(RT_TRUE);
            }
            else
            {
                set_clear_bgas(RT_TRUE);
            }
            clear_bg_gas = !clear_bg_gas;
        }
        else if(b == &select_btn)
        {
            /* 中键短按 — 暂未使用 */
        }
        else if(b == &left_btn)
        {
            beep_touch();
            if(!get_measuring_sta())
            {
                set_measuring_sta(RT_TRUE);
                rt_pin_write(LED_START_MS, RT_TRUE);
            }
            else
            {
                set_record_flag(RT_TRUE);
                set_measuring_sta(RT_FALSE);
                rt_pin_write(LED_START_MS, RT_FALSE);
            }
        }
        set_touch_sta(1);
        set_touch_status(RT_TRUE);
        reset_standby_cnt();
        break;

    /* ===== 长按 ===== */
    case LONG_PRESS_HOLD:
        if(b == &right_btn && !right_long_pressed)
        {
            beep_touch();
            right_long_pressed = RT_TRUE;
            right_long_pressed = RT_FALSE;
					
					/* 长按右键：零偏校准（读 0076），非传统 0047 */
            Set_zero_cal_sta(get_ir1_handler(), RT_FALSE);
            Set_zero_cal_flag(get_ir1_handler(), RT_TRUE);
            set_auto_zero_from_main(0U);
            set_user_data("0001");
            set_range_type(_50_PPM);
            set_ir_ops(ZERO_BIAS_CAL);
					
            set_right_key_press_sta(1);
        }
        else if(b == &select_btn && !mid_long_pressed)
        {
            /* 中键长按 — 关机 */
            if(eeprom_i2c_write(BAT_ACR, get_current_acr(), 2) == RT_EOK)
            {
                rt_kprintf("BAT_ACR write OK!\n");
            }
            rt_pin_write(LED_PWR_ON, 0);
            rt_enter_critical();
            IO_on(BEEP_PIN);
            CPU_TS_Tmr_Delay_MS(500);
            rt_exit_critical();
            IO_off(BEEP_PIN);
            rt_pin_write(PWR_ONOFF, 0);
            while(rt_pin_read(PWR_ON_DET) == 0) { ; }
            Updated_NVIC_SystemReset();
        }
        else if(b == &left_btn && !left_long_pressed)
        {
            /* 左键长按 — 暂未使用 */
        }
        set_touch_sta(1);
        set_touch_status(RT_TRUE);
        reset_standby_cnt();
        break;

    /* ===== 双击 ===== */
    case DOUBLE_CLICK:
        set_touch_sta(1);
        set_touch_status(RT_TRUE);
        reset_standby_cnt();
        break;

    default:
        break;
    }
}

/* ---- 按键轮询线程（5 ms） ---- */
ALIGN(RT_ALIGN_SIZE)
static char thread_btn_stack[512];
static struct rt_thread thread_btn;

void btn_thread_entry(void *p)
{
    while(1)
    {
        rt_thread_mdelay(5);
        button_ticks();
    }
}

/* ---- 初始化 ---- */
static const struct
{
    struct button *btn;
    char          *name;
    uint8_t      (*read_pin)(void);
} btn_defs[] =
{
    { &right_btn,  "btn_right", read_right_pin  },
    { &left_btn,   "btn_left",  read_left_pin   },
    { &select_btn, "select",    read_select_pin },
};

void btn_init(void)
{
    for(int i = 0; i < sizeof(btn_defs) / sizeof(btn_defs[0]); i++)
    {
        button_init(btn_defs[i].name, btn_defs[i].btn, btn_defs[i].read_pin, 0);
        button_attach(btn_defs[i].btn, SINGLE_CLICK,    button_callback);
        button_attach(btn_defs[i].btn, LONG_PRESS_HOLD,  button_callback);
        button_attach(btn_defs[i].btn, DOUBLE_CLICK,     button_callback);
        button_start(btn_defs[i].btn);
    }
}

int btn_task(void)
{
    rt_kprintf("btn_task init....\n");
    btn_init();

    set_clear_bgas(RT_FALSE);

    rt_thread_init(&thread_btn, "btn_thread", btn_thread_entry,
                   RT_NULL, &thread_btn_stack[0], sizeof(thread_btn_stack), 2, 5);
    if(rt_thread_startup(&thread_btn) == RT_EOK)
    {
        rt_kprintf("multi_btn started\n");
    }

    return RT_EOK;
}
