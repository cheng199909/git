/*
 * ui_ScreenDevInfo.c
 * Editor for the texts shown in the home header and on the About page.
 * Opened from the 50ppm login with password 1800.
 */
#include "../ui.h"
#include <stdio.h>
#include <string.h>
#include "cJSON_process.h"

#define ROW_MODEL       DEV_INFO_COUNT
#define ROW_SN          (DEV_INFO_COUNT + 1)
#define ROW_COUNT       (DEV_INFO_COUNT + 2)
#define ROW_H           46
#define LIST_TOP        48
#define LIST_H_FULL     372
#define LIST_H_EDIT     200
#define KB_H            230

/* UTF-8 for " (c) CIEP Group(TM) 2026". */
#define HOME_SUFFIX     " \xC2\xA9 CIEP Group\xE2\x84\xA2 2026"

#define ASCII_NO_HASH   " !\"$%&'()*+,-./0123456789:;<=>?@" \
                        "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" \
                        "abcdefghijklmnopqrstuvwxyz{|}~"
#define ASCII_ALL       "#" ASCII_NO_HASH

typedef struct
{
    const char *name;
    const char *def;
    uint8_t max_len;
} info_row_t;

static const info_row_t s_rows[ROW_COUNT] =
{
    { "Home",      "SF6 LeakHawk iSF6-718",      24 },
    { "Title",     "SF6 LeakHawk",               24 },
    { "Version",   "V2.1.0",                     16 },
    { "Input",     "8.4V DC 4A",                 16 },
    { "Li-ion",    "7.4V 9000mAh",               16 },
    { "Copyright", "Copyright @2026 CIEP Group", 32 },
    { "Model",     "",                           MODEL_SN_MAX_LEN },
    { "Serial No", "",                           MODEL_SN_MAX_LEN }
};

/* Display order in the editor. */
static const uint8_t s_order[ROW_COUNT] =
{
    DEV_INFO_HOME, DEV_INFO_TITLE, ROW_MODEL, ROW_SN,
    DEV_INFO_VERSION, DEV_INFO_INPUT, DEV_INFO_BATTERY, DEV_INFO_COPYRIGHT
};

lv_obj_t *ui_about_val[3];

static dev_info_t s_info;
static uint8_t s_info_ready;
static lv_obj_t *s_scr;
static lv_obj_t *s_list;
static lv_obj_t *s_kb;
static lv_obj_t *s_ta[ROW_COUNT];

/* Copy printable ASCII only, limited to max_len characters. */
static void copy_ascii(char *dst, const char *src, uint8_t max_len)
{
    char tmp[DEV_INFO_STR_SIZE];
    uint8_t n = 0U;
    unsigned char c;

    while ((*src != '\0') && (n < max_len) && (n < (DEV_INFO_STR_SIZE - 1)))
    {
        c = (unsigned char)*src++;
        if ((c >= 0x20U) && (c <= 0x7EU))
        {
            tmp[n++] = (char)c;
        }
    }
    tmp[n] = '\0';
    strcpy(dst, tmp);
}

static void info_defaults(dev_info_t *info)
{
    int i;

    memset(info, 0, sizeof(*info));
    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        copy_ascii(info->text[i], s_rows[i].def, s_rows[i].max_len);
    }
}

static void info_ensure(void)
{
    if (s_info_ready == 0U)
    {
        info_defaults(&s_info);
        s_info_ready = 1U;
    }
}

static void set_label(lv_obj_t *lab, const char *txt)
{
    if (lab != NULL)
    {
        lv_label_set_text(lab, txt);
    }
}

/* Push the current texts to the home header and the About page. */
void ui_dev_info_apply(void)
{
    char buf[DEV_INFO_STR_SIZE + 32];
    const char *home;
    lv_coord_t def_w;
    lv_coord_t cur_w;

    info_ensure();
    home = s_info.text[DEV_INFO_HOME];
    if (ui_LOGO1 != NULL)
    {
        snprintf(buf, sizeof(buf), "%s%s", home, HOME_SUFFIX);
        lv_label_set_text(ui_LOGO1, buf);
        /* Keep the left edge where the default text starts. */
        snprintf(buf, sizeof(buf), "%s%s", s_rows[DEV_INFO_HOME].def, HOME_SUFFIX);
        def_w = lv_txt_get_width(buf, strlen(buf), &ui_font_FontBold10, 0, LV_TEXT_FLAG_NONE);
        cur_w = lv_txt_get_width(lv_label_get_text(ui_LOGO1),
                                 strlen(lv_label_get_text(ui_LOGO1)),
                                 &ui_font_FontBold10, 0, LV_TEXT_FLAG_NONE);
        lv_obj_set_x(ui_LOGO1, (lv_coord_t)(-110 + ((cur_w - def_w) / 2)));
    }
    set_label(ui_TextArea123, s_info.text[DEV_INFO_TITLE]);
    set_label(ui_about_val[0], s_info.text[DEV_INFO_VERSION]);
    set_label(ui_about_val[1], s_info.text[DEV_INFO_INPUT]);
    set_label(ui_about_val[2], s_info.text[DEV_INFO_BATTERY]);
    set_label(ui_Label333, s_info.text[DEV_INFO_COPYRIGHT]);
    set_label(ui_Label_model, model);
    set_label(ui_Label_sn, sn);
}

/* Load saved texts from the SD card; defaults remain if absent. */
void ui_dev_info_load(void)
{
    int i;

    info_defaults(&s_info);
    s_info_ready = 1U;
    if (dev_info_read(&s_info) == FR_OK)
    {
        for (i = 0; i < DEV_INFO_COUNT; i++)
        {
            copy_ascii(s_info.text[i], s_info.text[i], s_rows[i].max_len);
        }
        rt_kprintf("[DevInfo] loaded\n");
    }
    ui_dev_info_apply();
}

static void kb_hide(void)
{
    lv_obj_t *ta = lv_keyboard_get_textarea(s_kb);

    lv_keyboard_set_textarea(s_kb, NULL);
    lv_obj_add_flag(s_kb, LV_OBJ_FLAG_HIDDEN);
    lv_obj_set_height(s_list, LIST_H_FULL);
    if (ta != NULL)
    {
        lv_obj_clear_state(ta, LV_STATE_FOCUSED);
        lv_indev_reset(NULL, ta);
    }
}

static void ta_cb(lv_event_t *e)
{
    lv_event_code_t code = lv_event_get_code(e);
    lv_obj_t *ta = lv_event_get_target(e);

    if (code == LV_EVENT_CLICKED)
    {
        lv_keyboard_set_textarea(s_kb, ta);
        lv_obj_clear_flag(s_kb, LV_OBJ_FLAG_HIDDEN);
        lv_obj_move_foreground(s_kb);
        lv_obj_set_height(s_list, LIST_H_EDIT);
        lv_obj_update_layout(s_list);
        lv_obj_scroll_to_view(ta, LV_ANIM_OFF);
    }
    else if ((code == LV_EVENT_READY) || (code == LV_EVENT_CANCEL))
    {
        kb_hide();
    }
}

static void fill_rows(void)
{
    int i;

    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        lv_textarea_set_text(s_ta[i], s_info.text[i]);
    }
    lv_textarea_set_text(s_ta[ROW_MODEL], model);
    lv_textarea_set_text(s_ta[ROW_SN], sn);
}

/* Restore default texts in the form; model and serial number are kept. */
static void default_cb(lv_event_t *e)
{
    int i;

    (void)e;
    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        lv_textarea_set_text(s_ta[i], s_rows[i].def);
    }
}

static void save_cb(lv_event_t *e)
{
    static dev_info_t next;
    const char *new_model = lv_textarea_get_text(s_ta[ROW_MODEL]);
    const char *new_sn = lv_textarea_get_text(s_ta[ROW_SN]);
    int i;
    int changed = 0;

    (void)e;
    memset(&next, 0, sizeof(next));
    for (i = 0; i < DEV_INFO_COUNT; i++)
    {
        copy_ascii(next.text[i], lv_textarea_get_text(s_ta[i]), s_rows[i].max_len);
        if (strcmp(next.text[i], s_info.text[i]) != 0)
        {
            changed = 1;
        }
    }

    if (changed != 0)
    {
        if (dev_info_write(&next) != FR_OK)
        {
            lv_msgbox("Save failed. Check SD card or unplug USB.");
            return;
        }
        s_info = next;
    }
    if ((strncmp(new_model, model, MODEL_SN_MAX_LEN) != 0) ||
        (strncmp(new_sn, sn, MODEL_SN_MAX_LEN) != 0))
    {
        if (eeprom_save_model_sn(new_model, new_sn) != RT_EOK)
        {
            ui_dev_info_apply();
            lv_msgbox("Model/SN save failed");
            return;
        }
    }
    ui_dev_info_apply();
    lv_msgbox("Saved!");
}

static void close_cb(lv_event_t *e)
{
    (void)e;
    kb_hide();
    _ui_screen_change(&ui_Screen3, LV_SCR_LOAD_ANIM_FADE_ON, 100, 0, &ui_Screen3_screen_init);
    lv_timer_resume(timer_src3);
}

static void make_btn(const char *txt, lv_coord_t x, lv_coord_t y,
                     lv_coord_t w, lv_coord_t h, lv_event_cb_t cb)
{
    lv_obj_t *btn = lv_btn_create(s_scr);
    lv_obj_t *lab = lv_label_create(btn);

    lv_obj_set_pos(btn, x, y);
    lv_obj_set_size(btn, w, h);
    lv_label_set_text(lab, txt);
    lv_obj_center(lab);
    lv_obj_add_event_cb(btn, cb, LV_EVENT_CLICKED, NULL);
}

static void make_row(uint8_t id, lv_coord_t y)
{
    lv_obj_t *lab = lv_label_create(s_list);
    lv_obj_t *ta = lv_textarea_create(s_list);

    lv_label_set_text(lab, s_rows[id].name);
    lv_obj_set_pos(lab, 4, y + 10);
    lv_obj_set_style_text_font(lab, &lv_font_montserrat_16, LV_PART_MAIN);

    lv_textarea_set_one_line(ta, true);
    lv_textarea_set_accepted_chars(ta, (id >= ROW_MODEL) ? ASCII_NO_HASH : ASCII_ALL);
    lv_textarea_set_max_length(ta, s_rows[id].max_len);
    lv_obj_set_size(ta, 350, 40);
    lv_obj_set_pos(ta, 100, y);
    lv_obj_set_style_pad_ver(ta, 9, LV_PART_MAIN);
    lv_obj_set_style_pad_hor(ta, 8, LV_PART_MAIN);
    lv_obj_set_style_text_font(ta, &lv_font_montserrat_16, LV_PART_MAIN);
    lv_obj_add_event_cb(ta, ta_cb, LV_EVENT_ALL, NULL);
    s_ta[id] = ta;
}

static void screen_create(void)
{
    lv_obj_t *title;
    int i;

    s_scr = lv_obj_create(NULL);
    lv_obj_clear_flag(s_scr, LV_OBJ_FLAG_SCROLLABLE);
    lv_obj_set_style_text_font(s_scr, &lv_font_montserrat_18, LV_PART_MAIN);

    title = lv_label_create(s_scr);
    lv_label_set_text(title, "Device Info");
    lv_obj_align(title, LV_ALIGN_TOP_MID, 0, 12);
    lv_obj_set_style_text_font(title, &lv_font_montserrat_20, LV_PART_MAIN);
    make_btn(LV_SYMBOL_CLOSE, 424, 4, 50, 40, close_cb);

    s_list = lv_obj_create(s_scr);
    lv_obj_set_pos(s_list, 0, LIST_TOP);
    lv_obj_set_size(s_list, 480, LIST_H_FULL);
    lv_obj_set_style_pad_all(s_list, 6, LV_PART_MAIN);
    lv_obj_set_style_border_width(s_list, 0, LV_PART_MAIN);
    lv_obj_set_style_radius(s_list, 0, LV_PART_MAIN);
    lv_obj_set_scroll_dir(s_list, LV_DIR_VER);
    for (i = 0; i < ROW_COUNT; i++)
    {
        make_row(s_order[i], (lv_coord_t)(i * ROW_H));
    }

    make_btn("Default", 60, 428, 150, 44, default_cb);
    make_btn("Save", 270, 428, 150, 44, save_cb);

    s_kb = lv_keyboard_create(s_scr);
    lv_keyboard_set_mode(s_kb, LV_KEYBOARD_MODE_TEXT_LOWER);
    lv_obj_set_size(s_kb, 480, KB_H);
    lv_obj_align(s_kb, LV_ALIGN_BOTTOM_MID, 0, 0);
    lv_obj_set_style_text_font(s_kb, &lv_font_montserrat_18, LV_PART_MAIN);
    lv_obj_add_flag(s_kb, LV_OBJ_FLAG_HIDDEN);
}

/* Open the device info editor. */
void ui_dev_info_open(void)
{
    info_ensure();
    if (s_scr == NULL)
    {
        screen_create();
    }
    kb_hide();
    fill_rows();
    lv_obj_scroll_to_y(s_list, 0, LV_ANIM_OFF);
    lv_timer_pause(timer_src3);
    lv_scr_load_anim(s_scr, LV_SCR_LOAD_ANIM_FADE_ON, 200, 0, false);
}
