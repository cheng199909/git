/*
 * RS232 Master — Usage Examples
 *
 * PJ718 is the HOST (上位机).  This file shows how to control a slave
 * device (e.g. TCM temperature controller) using the master API.
 *
 * Every example maps to a concrete command from RS232_control_protocol.pdf.
 *
 * BUILD:  this file is #if 0 — not compiled.  Copy the call patterns
 *         into your application task code.
 */

#if 0  /* ========================== TEMPLATE ========================== */

#include "rs232_protocol.h"

/*--------------------------------------------------------------------
 * PDF §2.2.3  —  QUERY  the current temperature
 *
 *   HOST sends:   TC1:TCACTTEMP?\r
 *   SLAVE replies: TC1:TCACTTEMP=24.98\r
 *
 *   rs232_query() returns 5 (strlen("24.98")).
 *--------------------------------------------------------------------*/
void example_query(void)
{
    char val[32];
    int ret;

    ret = rs232_query("TC1", "TCACTTEMP", val, sizeof(val), 500);
    if (ret > 0)
    {
        rt_kprintf("TC1 actual temperature = %s °C\n", val);
    }
    else if (ret == RS232_ERR_TIMEOUT)
    {
        rt_kprintf("no response from TC1\n");
    }
    else
    {
        rt_kprintf("query error: %d\n", ret);
    }
}

/*--------------------------------------------------------------------
 * PDF §2.1.3  —  SET  the target temperature
 *
 *   HOST sends:   TC1:TCADJUSTTEMP=25\r
 *   SLAVE replies: CMD:REPLY=1\r
 *
 *   rs232_set() returns RS232_OK_SET (1) on success.
 *--------------------------------------------------------------------*/
void example_set(void)
{
    int ret;

    ret = rs232_set("TC1", "TCADJUSTTEMP", "25", 500);
    if (ret == RS232_OK_SET)
    {
        rt_kprintf("TC1 setpoint updated\n");

        /* §4.6: wait >= 50ms before next command */
        rt_thread_mdelay(60);

        /* §4.6: verify with a query */
        char val[32];
        ret = rs232_query("TC1", "TCADJUSTTEMP", val, sizeof(val), 500);
        if (ret > 0)
        {
            rt_kprintf("verified: TC1:TCADJUSTTEMP=%s\n", val);
        }
    }
    else if (ret == RS232_ERR_RANGE)
    {
        rt_kprintf("value out of range\n");
    }
    else if (ret == RS232_ERR_FORBIDDEN)
    {
        rt_kprintf("parameter is read-only\n");
    }
    else
    {
        rt_kprintf("set error: %d\n", ret);
    }
}

/*--------------------------------------------------------------------
 * PDF §2.3.3  —  SAVE  the current setpoint
 *
 *   HOST sends:   TC1:TCADJUSTTEMP!\r
 *   SLAVE replies: CMD:REPLY=8\r
 *
 *   rs232_save() returns RS232_OK_SAVE (8) on success.
 *--------------------------------------------------------------------*/
void example_save(void)
{
    int ret;

    /* First set, then save */
    rs232_set("TC1", "TCADJUSTTEMP", "30", 500);
    rt_thread_mdelay(60);

    ret = rs232_save("TC1", "TCADJUSTTEMP", 500);
    if (ret == RS232_OK_SAVE)
    {
        rt_kprintf("setpoint saved to non-volatile memory\n");
    }
    else
    {
        rt_kprintf("save error: %d\n", ret);
    }
}

/*--------------------------------------------------------------------
 * PDF §7.5  —  addressing a specific slave on a multi-drop bus
 *
 *   HOST sends:   TC1:TCACTTEMP?@3\r
 *   SLAVE replies: TC1:TCACTTEMP=24.5@3\r
 *
 *   The '@3' suffix tells slave #3 to respond; others ignore.
 *--------------------------------------------------------------------*/
void example_multi_drop(void)
{
    char val[32];

    rs232_set_target_addr(3);   /* talk to slave #3 */
    rs232_query("TC1", "TCACTTEMP", val, sizeof(val), 500);

    rs232_set_target_addr(0);   /* back to default */
}

/*--------------------------------------------------------------------
 * PDF §8.2  —  with XOR checksum enabled
 *
 *   HOST sends:   TC1:TCSW=1@0#50\r
 *   SLAVE replies: CMD:REPLY=1@0#7D\r
 *
 *   The '#50' and '#7D' are auto-calculated by the engine.
 *--------------------------------------------------------------------*/
void example_checksum(void)
{
    rs232_set_use_checksum(1);

    int ret = rs232_set("TC1", "TCSW", "1", 500);
    /* wire: TC1:TCSW=1#XX\r  ← XX auto-calculated */
    /* wire: CMD:REPLY=1#XX\r ← XX auto-verified   */

    if (ret == RS232_OK_SET)
    {
        rt_kprintf("switch turned ON (checksum verified)\n");
    }

    rs232_set_use_checksum(0);
}

/*--------------------------------------------------------------------
 * TYPICAL CONTROL LOOP  —  read sensor, adjust output
 *--------------------------------------------------------------------*/
void example_control_loop(void)
{
    char val[32];
    int ret;

    while (1)
    {
        /* 1. Read actual temperature */
        ret = rs232_query("TC1", "TCACTTEMP", val, sizeof(val), 500);
        if (ret <= 0)
        {
            rt_thread_mdelay(200);
            continue;
        }
        float actual = (float)atof(val);

        /* 2. Decide new setpoint based on actual value */
        if (actual < 24.0f)
        {
            rs232_set("TC1", "TCADJUSTTEMP", "26", 500);
        }
        else if (actual > 26.0f)
        {
            rs232_set("TC1", "TCADJUSTTEMP", "24", 500);
        }

        /* 3. Respect the ≥ 50ms inter-command interval (§4.6) */
        rt_thread_mdelay(100);
    }
}


void tcm_demo(void)
{
    char val[32];
    int  ret;

    /* ─── ① 查询当前设定温度 ───
     * HOST:  TC1:TCADJUSTTEMP?\r
     * SLAVE: TC1:TCADJUSTTEMP=25\r
     */
    ret = rs232_query("TC1", "TCADJUSTTEMP", val, sizeof(val), 500);
    if (ret > 0)
    {
        rt_kprintf("当前设定 = %s °C\n", val);   // "25"
    }

    rt_thread_mdelay(60);   /* §4.6: 命令间隔 ≥ 50ms */

    /* ─── ② 修改设定温度为 30°C ───
     * HOST:  TC1:TCADJUSTTEMP=30\r
     * SLAVE: CMD:REPLY=1\r
     */
    ret = rs232_set("TC1", "TCADJUSTTEMP", "30", 500);
    if (ret == RS232_OK_SET)
    {
        rt_kprintf("设定成功\n");
    }

    rt_thread_mdelay(60);

    /* ─── ③ 保存到非易失存储 ───
     * HOST:  TC1:TCADJUSTTEMP!\r
     * SLAVE: CMD:REPLY=8\r
     */
    ret = rs232_save("TC1", "TCADJUSTTEMP", 500);
    if (ret == RS232_OK_SAVE)
    {
        rt_kprintf("已保存，掉电不丢失\n");
    }

    rt_thread_mdelay(60);

    /* ─── ④ 回读验证 ───
     * HOST:  TC1:TCADJUSTTEMP?\r
     * SLAVE: TC1:TCADJUSTTEMP=30\r
     */
    ret = rs232_query("TC1", "TCADJUSTTEMP", val, sizeof(val), 500);
    if (ret > 0)
    {
        rt_kprintf("验证 = %s °C\n", val);        // "30"
    }
}

#endif /* ========================= END OF TEMPLATE ========================== */
