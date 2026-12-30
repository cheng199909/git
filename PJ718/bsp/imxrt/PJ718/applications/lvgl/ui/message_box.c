#include "../../lv_examples.h"
#include "ui.h"

static lv_obj_t * mbox = NULL; // 全局消息框对象
static const char * btns[] = {"OK", NULL}; // 按钮列表，以 NULL 结尾
static lv_obj_t * toast = NULL; // 无按钮、定时自动关闭的提示
static lv_timer_t * toast_timer = NULL;

//事件回调函数
static void event_cb(lv_event_t * e) 
{
    lv_obj_t * obj = lv_event_get_current_target(e);
    if (e->code == LV_EVENT_VALUE_CHANGED) 
		{
        // 用户点击按钮，关闭消息框
        lv_msgbox_close(mbox);
        mbox = NULL;
    }
		else if (e->code == LV_EVENT_DELETE) 
		{
        // 消息框被删除时，确保 mbox 置为 NULL
        mbox = NULL;
    }
}

// 创建消息框
lv_obj_t * lv_msgbox(const char* msg) 
{
    if (mbox == NULL) 
		{
        // 创建消息框
        mbox = lv_msgbox_create(NULL, "", msg, btns, false);

        // 设置消息框样式
        lv_obj_set_style_text_align(mbox, LV_TEXT_ALIGN_CENTER, LV_PART_MAIN | LV_STATE_DEFAULT);
        lv_obj_set_style_text_font(mbox, &ui_font_Font18, LV_PART_MAIN | LV_STATE_DEFAULT);
        lv_obj_set_flex_flow(mbox, LV_FLEX_FLOW_COLUMN);
        lv_obj_set_flex_align(mbox, LV_FLEX_ALIGN_CENTER, LV_FLEX_ALIGN_CENTER, LV_FLEX_ALIGN_CENTER);
        {
            lv_obj_t *ok_btns;
            lv_obj_t *txt;
            txt = lv_msgbox_get_text(mbox);
            if (txt != NULL)
            {
                lv_obj_set_style_text_align(txt, LV_TEXT_ALIGN_CENTER, 0);
            }
            ok_btns = lv_msgbox_get_btns(mbox);
            if (ok_btns != NULL)
            {
                lv_obj_set_width(ok_btns, 160);
                lv_obj_set_height(ok_btns, 48);
            }
        }

        // 添加事件回调
        lv_obj_add_event_cb(mbox, event_cb, LV_EVENT_VALUE_CHANGED, NULL);
        lv_obj_add_event_cb(mbox, event_cb, LV_EVENT_DELETE, NULL);

        // 居中显示消息框
        lv_obj_center(mbox);
    }
}

static void toast_close(void)
{
    if (toast_timer != NULL)
    {
        lv_timer_del(toast_timer);
        toast_timer = NULL;
    }
    if (toast != NULL)
    {
        lv_obj_t *obj = toast;
        toast = NULL;
        lv_msgbox_close(obj);
    }
}

static void toast_timer_cb(lv_timer_t *timer)
{
    (void)timer;
    toast_timer = NULL;
    toast_close();
}

static void toast_delete_cb(lv_event_t *e)
{
    (void)e;
    toast = NULL;
    if (toast_timer != NULL)
    {
        lv_timer_del(toast_timer);
        toast_timer = NULL;
    }
}

// 显示不带按钮的提示，ms 毫秒后自动关闭
void lv_msgbox_timed(const char *msg, uint32_t ms)
{
    lv_obj_t *txt;

    toast_close();
    toast = lv_msgbox_create(NULL, "", msg, NULL, false);
    if (toast == NULL)
    {
        return;
    }
    lv_obj_set_style_text_align(toast, LV_TEXT_ALIGN_CENTER, LV_PART_MAIN | LV_STATE_DEFAULT);
    lv_obj_set_style_text_font(toast, &ui_font_Font18, LV_PART_MAIN | LV_STATE_DEFAULT);
    txt = lv_msgbox_get_text(toast);
    if (txt != NULL)
    {
        lv_obj_set_style_text_align(txt, LV_TEXT_ALIGN_CENTER, 0);
    }
    lv_obj_add_event_cb(toast, toast_delete_cb, LV_EVENT_DELETE, NULL);
    lv_obj_center(toast);
    toast_timer = lv_timer_create(toast_timer_cb, ms, NULL);
    if (toast_timer != NULL)
    {
        lv_timer_set_repeat_count(toast_timer, 1);
    }
}
