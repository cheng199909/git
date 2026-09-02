#include "../../lv_examples.h"
#include "ui.h"

static lv_obj_t * mbox = NULL; // 全局消息框对象
static const char * btns[] = {"OK", NULL}; // 按钮列表，以 NULL 结尾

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

        // 添加事件回调
        lv_obj_add_event_cb(mbox, event_cb, LV_EVENT_VALUE_CHANGED, NULL);
        lv_obj_add_event_cb(mbox, event_cb, LV_EVENT_DELETE, NULL);

        // 居中显示消息框
        lv_obj_center(mbox);
    }
}