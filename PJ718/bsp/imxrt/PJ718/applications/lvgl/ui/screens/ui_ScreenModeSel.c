#include "../ui.h"
#include "public.h"
#include <stdio.h>

#define MODE_SEL_TIMEOUT_SEC  30

lv_obj_t *ui_ScreenModeSel = NULL;

static lv_obj_t *label_mode_title;
static lv_obj_t *label_mode_hint;
static lv_obj_t *label_mode_auto;
static lv_obj_t *btn_mode_quick;
static lv_obj_t *btn_mode_normal;
static lv_obj_t *btn_mode_precise;
static lv_obj_t *btn_mode_skip;
static lv_timer_t *timer_mode_sel = NULL;
static int mode_sel_remain = MODE_SEL_TIMEOUT_SEC;
static uint8_t mode_sel_finished = 0U;

static void mode_sel_stop_timer(void)
{
		if (timer_mode_sel != NULL)
		{
				lv_timer_del(timer_mode_sel);
				timer_mode_sel = NULL;
		}
}

static void mode_sel_finish(measuring_mode_t mode)
{
		if (mode_sel_finished != 0U)
		{
				return;
		}
		mode_sel_finished = 1U;
		mode_sel_stop_timer();
		ui_boot_enter_measure(mode);
}

static void mode_sel_timer_cb(lv_timer_t *timer)
{
		char buff[40];

		(void)timer;
		if (mode_sel_finished != 0U)
		{
				return;
		}
		if (mode_sel_remain > 0)
		{
				mode_sel_remain--;
				if (label_mode_auto != NULL)
				{
						snprintf(buff, sizeof(buff), "Auto enter  %d  s", mode_sel_remain);
						lv_label_set_text(label_mode_auto, buff);
				}
		}
		if (mode_sel_remain <= 0)
		{
				rt_kprintf("ModeSel timeout -> PRECISE\n");
				mode_sel_finish(PRECISIE_MODE);
		}
}

static void mode_btn_event_cb(lv_event_t *e)
{
		measuring_mode_t mode;

		if (lv_event_get_code(e) != LV_EVENT_CLICKED)
		{
				return;
		}
		mode = (measuring_mode_t)(int)(rt_ubase_t)lv_event_get_user_data(e);
		rt_kprintf("ModeSel pick mode=%d\n", (int)mode);
		mode_sel_finish(mode);
}

static void skip_btn_event_cb(lv_event_t *e)
{
		if (lv_event_get_code(e) != LV_EVENT_CLICKED)
		{
				return;
		}
		rt_kprintf("ModeSel skip -> PRECISE\n");
		mode_sel_finish(PRECISIE_MODE);
}

static void ui_event_ScreenModeSel(lv_event_t *e)
{
		char buff[40];

		if (lv_event_get_code(e) != LV_EVENT_SCREEN_LOADED)
		{
				return;
		}
		mode_sel_finished = 0U;
		mode_sel_remain = (int)g_mode_sel_sec;
		ui_tec_sw_sync();
		if (label_mode_auto != NULL)
		{
				snprintf(buff, sizeof(buff), "Auto enter  %d  s", mode_sel_remain);
				lv_label_set_text(label_mode_auto, buff);
		}
		mode_sel_stop_timer();
		timer_mode_sel = lv_timer_create(mode_sel_timer_cb, 1000, NULL);
		rt_kprintf("ModeSel loaded, timeout=%d\n", (int)g_mode_sel_sec);
}

/* 纯文字按钮：避免图片/中文字体在开机阶段触发异常 */
static lv_obj_t *mode_sel_make_btn(lv_obj_t *parent, const char *txt,
                                   uint32_t bg_color, uint32_t press_color,
                                   int16_t x, int16_t y, measuring_mode_t mode)
{
		lv_obj_t *btn;
		lv_obj_t *lab;

		btn = lv_btn_create(parent);
		lv_obj_set_width(btn, 120);
		lv_obj_set_height(btn, 120);
		lv_obj_set_x(btn, x);
		lv_obj_set_y(btn, y);
		lv_obj_set_align(btn, LV_ALIGN_CENTER);
		lv_obj_set_style_radius(btn, 8, 0);
		lv_obj_set_style_bg_color(btn, lv_color_hex(bg_color), LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_bg_opa(btn, LV_OPA_COVER, LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_border_width(btn, 3, LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_border_color(btn, lv_color_hex(bg_color), LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_bg_color(btn, lv_color_hex(press_color), LV_PART_MAIN | LV_STATE_PRESSED);

		lab = lv_label_create(btn);
		lv_label_set_text(lab, txt);
		lv_obj_set_style_text_font(lab, &lv_font_montserrat_20, LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_center(lab);

		lv_obj_add_event_cb(btn, mode_btn_event_cb, LV_EVENT_CLICKED, (void *)(rt_ubase_t)mode);
		return btn;
}

void ui_ScreenModeSel_screen_init(void)
{
		lv_obj_t *skip_lab;

		if (ui_ScreenModeSel != NULL)
		{
				return;
		}

		rt_kprintf("ModeSel: create begin\n");
		ui_ScreenModeSel = lv_obj_create(NULL);
		if (ui_ScreenModeSel == NULL)
		{
				rt_kprintf("ModeSel: create FAIL\n");
				return;
		}
		lv_obj_clear_flag(ui_ScreenModeSel, LV_OBJ_FLAG_SCROLLABLE);
		lv_obj_set_style_bg_color(ui_ScreenModeSel, lv_color_hex(0xF5F7FA), LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_bg_opa(ui_ScreenModeSel, LV_OPA_COVER, LV_PART_MAIN | LV_STATE_DEFAULT);
		rt_thread_mdelay(5);

		label_mode_title = lv_label_create(ui_ScreenModeSel);
		lv_obj_set_align(label_mode_title, LV_ALIGN_TOP_MID);
		lv_obj_set_y(label_mode_title, 40);
		lv_label_set_text(label_mode_title, "Select Mode");
		lv_obj_set_style_text_font(label_mode_title, &lv_font_montserrat_28, LV_PART_MAIN | LV_STATE_DEFAULT);
		rt_kprintf("ModeSel: title ok\n");
		rt_thread_mdelay(5);

		label_mode_hint = lv_label_create(ui_ScreenModeSel);
		lv_obj_set_align(label_mode_hint, LV_ALIGN_TOP_MID);
		lv_obj_set_y(label_mode_hint, 80);
		lv_label_set_text(label_mode_hint, "Skip / timeout = Precise");
		lv_obj_set_style_text_font(label_mode_hint, &lv_font_montserrat_16, LV_PART_MAIN | LV_STATE_DEFAULT);
		rt_thread_mdelay(5);

		btn_mode_quick = mode_sel_make_btn(ui_ScreenModeSel, "Quick", 0xF0A56A, 0xCC6900,
		                                   -140, 10, QUICK_MODE);
		rt_kprintf("ModeSel: quick ok\n");
		rt_thread_mdelay(5);

		btn_mode_normal = mode_sel_make_btn(ui_ScreenModeSel, "Std", 0x6EB6C9, 0x104E8B,
		                                    0, 10, STANDARD_MODE);
		rt_kprintf("ModeSel: std ok\n");
		rt_thread_mdelay(5);

		btn_mode_precise = mode_sel_make_btn(ui_ScreenModeSel, "Prec", 0xC4B0E0, 0x6A1E9C,
		                                     140, 10, PRECISIE_MODE);
		lv_obj_set_style_border_color(btn_mode_precise, lv_color_hex(0x6A1E9C), LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_set_style_border_width(btn_mode_precise, 4, LV_PART_MAIN | LV_STATE_DEFAULT);
		rt_kprintf("ModeSel: prec ok\n");
		rt_thread_mdelay(5);

		{
				lv_obj_t *tec_lab;

				tec_lab = lv_label_create(ui_ScreenModeSel);
				lv_obj_set_align(tec_lab, LV_ALIGN_BOTTOM_MID);
				lv_obj_set_x(tec_lab, -52);
				lv_obj_set_y(tec_lab, -128);
				lv_label_set_text(tec_lab, "Temp");
				lv_obj_set_style_text_font(tec_lab, &lv_font_montserrat_20, LV_PART_MAIN | LV_STATE_DEFAULT);

				ui_TecSwMode = lv_switch_create(ui_ScreenModeSel);
				lv_obj_set_width(ui_TecSwMode, 55);
				lv_obj_set_height(ui_TecSwMode, 26);
				lv_obj_set_align(ui_TecSwMode, LV_ALIGN_BOTTOM_MID);
				lv_obj_set_x(ui_TecSwMode, 28);
				lv_obj_set_y(ui_TecSwMode, -128);
				if (get_tec_user() != 0U)
				{
						lv_obj_add_state(ui_TecSwMode, LV_STATE_CHECKED);
				}
				lv_obj_add_event_cb(ui_TecSwMode, ui_event_tec_sw, LV_EVENT_VALUE_CHANGED, NULL);
		}

		btn_mode_skip = lv_btn_create(ui_ScreenModeSel);
		lv_obj_set_width(btn_mode_skip, 120);
		lv_obj_set_height(btn_mode_skip, 44);
		lv_obj_set_align(btn_mode_skip, LV_ALIGN_BOTTOM_MID);
		lv_obj_set_y(btn_mode_skip, -70);
		lv_obj_set_style_bg_color(btn_mode_skip, lv_color_hex(0x9E9E9E), LV_PART_MAIN | LV_STATE_DEFAULT);
		skip_lab = lv_label_create(btn_mode_skip);
		lv_label_set_text(skip_lab, "Skip");
		lv_obj_set_style_text_font(skip_lab, &lv_font_montserrat_20, LV_PART_MAIN | LV_STATE_DEFAULT);
		lv_obj_center(skip_lab);
		lv_obj_add_event_cb(btn_mode_skip, skip_btn_event_cb, LV_EVENT_CLICKED, NULL);

		label_mode_auto = lv_label_create(ui_ScreenModeSel);
		lv_obj_set_align(label_mode_auto, LV_ALIGN_BOTTOM_MID);
		lv_obj_set_y(label_mode_auto, -28);
		lv_label_set_text(label_mode_auto, "Auto enter  30  s");
		lv_obj_set_style_text_font(label_mode_auto, &lv_font_montserrat_16, LV_PART_MAIN | LV_STATE_DEFAULT);

		lv_obj_add_event_cb(ui_ScreenModeSel, ui_event_ScreenModeSel, LV_EVENT_ALL, NULL);
		rt_kprintf("ModeSel: create end\n");
}
