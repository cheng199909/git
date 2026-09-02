/*
 * RS232 Control Protocol V3.0 — Master (上位机) Implementation
 *
 * PJ718 acts as the HOST, sending commands to a slave device
 * (e.g. TCM temperature controller) over UART2 (57600, 8N1).
 *
 * References: RS232_control_protocol.pdf  (Chengdu Yexian Technology)
 */

#include "rs232_protocol.h"
#include <rtdevice.h>
#include <string.h>
#include <stdio.h>
#include <stdlib.h>
#include "public.h"
#include "eeprom.h"
#include "parameter.h"
/*===========================================================================
 * Configuration
 *===========================================================================*/
#ifndef RS232_UART_NAME
#define RS232_UART_NAME         "uart2"
#endif
#ifndef RS232_RX_BUF_SIZE
#define RS232_RX_BUF_SIZE       256
#endif

/*===========================================================================
 * Static state
 *===========================================================================*/
static rt_device_t  _serial     = RT_NULL;
static rt_sem_t     _rx_sem     = RT_NULL;
static rt_mutex_t   _tx_mtx     = RT_NULL;
static int          _ready      = 0;        /* set after init succeeds         */
static uint8_t      _target_addr = 0;      /*   slave address              */
static int          _use_cs     = 0;       /*   append XOR checksum        */
static int          _debug      = 0;

/*===========================================================================
 * XOR Checksum  
 *===========================================================================*/
static uint8_t _cs_calc(const char *s, int len)
{
    uint8_t cs = 0;
    while (len--)
    {
        cs ^= (uint8_t)*s++;
    }
    return cs;
}

/*===========================================================================
 * Command builder
 *
 * Formats a command string in _tx_buf.
 * Returns byte count (including \r).
 *===========================================================================*/
static char _tx_buf[RS232_RX_BUF_SIZE];

static int _build_cmd(const char *module, const char *param,
                      const char *value, char op)
{
    int len;

    /* Body: MODULE:PARAM[op][VALUE]  (op = '?', '!', or '=') */
    if (value)
    {
        len = snprintf(_tx_buf, sizeof(_tx_buf), "%s:%s=%s",
                       module, param, value);
    }
    else
    {
        len = snprintf(_tx_buf, sizeof(_tx_buf), "%s:%s%c",
                       module, param, op);
    }

    /* append address suffix */
    if (_target_addr != 0)
    {
        len += snprintf(_tx_buf + len, sizeof(_tx_buf) - len,
                        "@%d", _target_addr);
    }

    /*   append XOR checksum */
    if (_use_cs)
    {
        uint8_t cs = _cs_calc(_tx_buf, len);
        len += snprintf(_tx_buf + len, sizeof(_tx_buf) - len,
                        "#%02X", cs);
    }

    /* Terminator  */
    _tx_buf[len++] = '\r';
   
    
    return len;
}

/*===========================================================================
 * RX helpers
 *===========================================================================*/

/* Discard any stale bytes lingering in the UART RX buffer. */
static void _drain_rx(void)
{
    char sink[64];
    if (!_serial)
    {
        return;
    }
    while (rt_device_read(_serial, 0, sink, sizeof(sink)) > 0)
    {
        /* nothing */
    }
    if (_rx_sem)
    {
        rt_sem_control(_rx_sem, RT_IPC_CMD_RESET, RT_NULL);
    }
}

/* Read response from slave into buf, terminated by \r, with timeout.
 * Returns byte count (excluding \r), or -1 on timeout, -2 on overflow. */
static int _recv_resp(char *buf, int bufsz, int timeout_ms)
{
    int len = 0;
    char ch;

    if (!_serial || !_rx_sem)
    {
        return -2;
    }

    while (1)
    {
        if (rt_sem_take(_rx_sem,rt_tick_from_millisecond(timeout_ms)) != RT_EOK)
        {
            return -1;   /* timeout */
        }

        while (rt_device_read(_serial, 0, &ch, 1) > 0)
        {
            if (ch == '\r')
            {
                buf[len] = '\0';
                return len;
            }
            if (ch == '\n')
            {
                continue;
            }
            if (len < bufsz - 1)
            {
                buf[len++] = ch;
            }
            else
            {
                return -2;   /* overflow */
            }
        }
        timeout_ms = 50;   /* shorten timeout between chars */
    }
}

/*===========================================================================
 * Response parser
 *
 * Two response formats:
 *   CMD:REPLY=N           →  set / save response, or any error
 *   MODULE:PARAM=VALUE    →  query success
 *===========================================================================*/

/* Parse "CMD:REPLY=N" → return N (0..8), or -1 if not a CMD:REPLY. */
static int _parse_reply_code(const char *resp)
{
    int code;
    if (sscanf(resp, "CMD:REPLY=%d", &code) == 1)
    {
        return code;
    }
    return -1;
}

/* Parse "MODULE:PARAM=VALUE" → copy VALUE into out, return length.
 * Returns -1 if the format doesn't match or module/param don't match. */
static int _parse_query_value(const char *resp,
                              const char *module, const char *param,
                              char *out, int out_sz)
{
    const char *colon, *eq;
    int mlen, plen;

    colon = strchr(resp, ':');
    eq    = strchr(resp, '=');
    if (!colon || !eq || eq < colon)
    {
        return RS232_ERR_FORMAT;
    }

    mlen = (int)(colon - resp);
    plen = (int)(eq - colon - 1);

    /* Verify module and param match (optional: helps detect cross-talk) */
    if ((int)strlen(module) != mlen || memcmp(resp, module, mlen))
    {
        return RS232_ERR_FORMAT;
    }
    if ((int)strlen(param) != plen || memcmp(colon + 1, param, plen))
    {
        return RS232_ERR_FORMAT;
    }

    /* Copy value after '=' */
    {
        const char *val = eq + 1;
        int vlen = (int)strlen(val);
        if (vlen >= out_sz)
        {
            vlen = out_sz - 1;
        }
        memcpy(out, val, vlen);
        out[vlen] = '\0';
    }
    return (int)strlen(out);
}

/*===========================================================================
 * RX interrupt callback
 *===========================================================================*/
static rt_err_t _rx_cb(rt_device_t dev, rt_size_t size)
{
    if (_rx_sem)
    {
        rt_sem_release(_rx_sem);
    }
    return RT_EOK;
}

/*===========================================================================
 * Public API
 *===========================================================================*/

int rs232_query(const char *module, const char *param,char *value, int value_sz, int timeout_ms)
{
    int cmd_len, resp_len, code;

    if (!_ready)
    {
        return RS232_ERR_IO;
    }

    /* 1. Build command */
    cmd_len = _build_cmd(module, param, NULL, '?');

    /* 2. Drain then send */
    rt_mutex_take(_tx_mtx, RT_WAITING_FOREVER);
    _drain_rx();

    if (_debug)
    {
        rt_kprintf("[RS232] TX: %.*s\n", cmd_len - 1, _tx_buf);
    }

    rt_device_write(_serial, 0, _tx_buf, cmd_len);

    /* 3. Receive response */
    {
        char resp[RS232_RX_BUF_SIZE];
        resp_len = _recv_resp(resp, sizeof(resp), timeout_ms);
        rt_mutex_release(_tx_mtx);

        if (resp_len < 0)
        {
            return (resp_len == -1) ? RS232_ERR_TIMEOUT : RS232_ERR_IO;
        }

        if (_debug)
        {
            rt_kprintf("[RS232] RX: %s\n", resp);
        }

        /* 4. Parse */
        code = _parse_reply_code(resp);
        if (code >= 0)
        {
            /* Slave returned an error / set-like response */
            return (code == 1) ? 1 : -(code + 100);
            /* Map slave error codes to distinct negative values:
             *   CMD:REPLY=0 → -100
             *   CMD:REPLY=2 → -102
             *   ...
             *   CMD:REPLY=1 → 1 (unexpected for query, but not an error) */
        }

        return _parse_query_value(resp, module, param, value, value_sz);
    }
}

int rs232_set(const char *module, const char *param,const char *value, int timeout_ms)
{
    int cmd_len, resp_len, code;

    if (!_ready)
    {
        return RS232_ERR_IO;
    }

    cmd_len = _build_cmd(module, param, value, '=');

    rt_mutex_take(_tx_mtx, RT_WAITING_FOREVER);
    _drain_rx();

    if (_debug)
    {
        rt_kprintf("[RS232] TX: %.*s\n", cmd_len - 1, _tx_buf);
    }

    rt_device_write(_serial, 0, _tx_buf, cmd_len);

    {
        char resp[RS232_RX_BUF_SIZE];
        resp_len = _recv_resp(resp, sizeof(resp), timeout_ms);
        rt_mutex_release(_tx_mtx);

        if (resp_len < 0)
        {
            return (resp_len == -1) ? RS232_ERR_TIMEOUT : RS232_ERR_IO;
        }

        if (_debug)
        {
            rt_kprintf("[RS232] RX: %s\n", resp);
        }

        code = _parse_reply_code(resp);
        if (code >= 0)
        {
            return code;   /* 1 = success, 0/2-7 = slave error */
        }
        return RS232_ERR_FORMAT;
    }
}

int rs232_save(const char *module, const char *param, int timeout_ms)
{
    int cmd_len, resp_len, code;

    if (!_ready)
    {
        return RS232_ERR_IO;
    }

    cmd_len = _build_cmd(module, param, NULL, '!');
    
    rt_mutex_take(_tx_mtx, RT_WAITING_FOREVER);
    _drain_rx();

    if (_debug)
    {
        rt_kprintf("[RS232] TX: %.*s\n", cmd_len - 1, _tx_buf);
    }

    rt_device_write(_serial, 0, _tx_buf, cmd_len);

    {
        char resp[RS232_RX_BUF_SIZE];
        resp_len = _recv_resp(resp, sizeof(resp), timeout_ms);
        rt_mutex_release(_tx_mtx);

        if (resp_len < 0)
        {
            return (resp_len == -1) ? RS232_ERR_TIMEOUT : RS232_ERR_IO;
        }

        if (_debug)
        {
            rt_kprintf("[RS232] RX: %s\n", resp);
        }

        code = _parse_reply_code(resp);
        if (code >= 0)
        {
            return code;   /* 8 = success, 0/2-7 = slave error */
        }
        return RS232_ERR_FORMAT;
    }
}

void    rs232_set_target_addr(uint8_t addr) { _target_addr = addr; }
uint8_t rs232_get_target_addr(void)         { return _target_addr; }
void    rs232_set_use_checksum(int on)      { _use_cs = on; }
int     rs232_get_use_checksum(void)        { return _use_cs; }

/*===========================================================================
 * Initialization
 *===========================================================================*/
int rs232_master_init(void)
{
    rt_err_t r;

    rt_kprintf("[RS232] master init on %s (57600 baud)\n", RS232_UART_NAME);

    /* UART2 may not be registered yet — wait up to 3 seconds */
    {
        int retry = 0;
        while (!(_serial = rt_device_find(RS232_UART_NAME)) && retry < 300)
        {
            rt_thread_mdelay(10);
            retry++;
        }
    }
    if (!_serial)
    {
        rt_kprintf("[RS232] ERROR: %s not found after 3s\n", RS232_UART_NAME);
        return RS232_ERR_IO;
    }

    _rx_sem = rt_sem_create("rs232rx", 0, RT_IPC_FLAG_FIFO);
    _tx_mtx = rt_mutex_create("rs232tx", RT_IPC_FLAG_FIFO);
    if (!_rx_sem || !_tx_mtx)
    {
        rt_kprintf("[RS232] ERROR: ipc create failed\n");
        _serial = RT_NULL;
        return RS232_ERR_IO;
    }
    rt_kprintf("open uart2 device\n" );  
    r = rt_device_open(_serial, RT_DEVICE_OFLAG_RDWR | RT_DEVICE_FLAG_INT_RX);
    if (r != RT_EOK)
    {
        rt_kprintf("[RS232] ERROR: open failed (%d)\n", r);
        rt_sem_delete(_rx_sem);  _rx_sem = RT_NULL;
        rt_mutex_delete(_tx_mtx); _tx_mtx = RT_NULL;
        _serial = RT_NULL;
        return RS232_ERR_IO;
    }

    rt_device_set_rx_indicate(_serial, _rx_cb);

    _ready = 1;
    rt_kprintf("[RS232] ready (addr=%d, cs=%s)\n", _target_addr, _use_cs ? "on" : "off");
    return 0;
}
INIT_APP_EXPORT(rs232_master_init);

/*===========================================================================
 * MSH debug
 *===========================================================================*/
#ifdef RT_USING_FINSH
#include <finsh.h>

static void _sh_dbg_on(void)
{
    _debug = 1;
    rt_kprintf("RS232 debug ON\n");
}

static void _sh_dbg_off(void)
{
    _debug = 0;
    rt_kprintf("RS232 debug OFF\n");
}

static void _sh_query(int argc, char **argv)
{
    if (argc < 3)
    {
        rt_kprintf("usage: rs232_query MODULE PARAM [timeout_ms]\n");
        return;
    }
    char val[64];
    int to = (argc > 3) ? atoi(argv[3]) : 500;
    int ret = rs232_query(argv[1], argv[2], val, sizeof(val), to);
    if (ret > 0)
    {
        rt_kprintf("%s:%s=%s\n", argv[1], argv[2], val);
    }
    else
    {
        rt_kprintf("error: %d\n", ret);
    }
}

static void _sh_set(int argc, char **argv)
{
    if (argc < 4)
    {
        rt_kprintf("usage: rs232_set MODULE PARAM VALUE [timeout_ms]\n");
        return;
    }
    int to = (argc > 4) ? atoi(argv[4]) : 500;
    int ret = rs232_set(argv[1], argv[2], argv[3], to);
    rt_kprintf("CMD:REPLY=%d\n", ret);
}

MSH_CMD_EXPORT(_sh_dbg_on,  "Enable RS232 debug output");
MSH_CMD_EXPORT(_sh_dbg_off, "Disable RS232 debug output");
MSH_CMD_EXPORT(_sh_query,   "rs232_query MODULE PARAM [timeout_ms]");
MSH_CMD_EXPORT(_sh_set,     "rs232_set MODULE PARAM VALUE [timeout_ms]");

/* --- temperature-control shortcuts (§2.1.3, §2.2.3, §2.3.3) --- */

static void _sh_tcm_read(void)
{
    char val[32];
    int ret = rs232_query("TC1", "TCACTTEMP", val, sizeof(val), 500);
    if (ret > 0)
    {
        rt_kprintf("TC1 actual temp = %s ^C\n", val);
    }
    else if (ret == RS232_ERR_TIMEOUT)
    {
        rt_kprintf("no response\n");
    }
    else
    {
        rt_kprintf("error: %d\n", ret);
    }
}

static void _sh_tcm_set(int argc, char **argv)
{
    if (argc < 2)
    {
        rt_kprintf("usage: tcm_set <temperature>\n");
        rt_kprintf("  e.g. tcm_set 25\n");
        return;
    }
		union_float_t data;
    int ret = rs232_set("TC1", "TCADJTEMP", argv[1], 500);
		data.val = atof(argv[1]);
	  eeprom_i2c_write(SET_TEMP,data.data,4);
    set_temp(data.val);
    if (ret == RS232_OK_SET)
    {
        rt_kprintf("setpoint = %s ^C  [CMD:REPLY=1]\n", argv[1]);
    }
    else
    {
        rt_kprintf("CMD:REPLY=%d\n", ret);
    }
}

static void _sh_tcm_save(void)
{
    int ret = rs232_save("TC1", "TCADJTEMP", 500);
    if (ret == RS232_OK_SAVE)
    {
        rt_kprintf("setpoint saved  [CMD:REPLY=8]\n");
    }
    else
    {
        rt_kprintf("CMD:REPLY=%d\n", ret);
    }
}

MSH_CMD_EXPORT(_sh_tcm_read, "Query TC1 actual temperature  (§2.2.3)");
MSH_CMD_EXPORT(_sh_tcm_set,  "Set TC1 target temp, e.g. tcm_set 25  (§2.1.3)");
MSH_CMD_EXPORT(_sh_tcm_save, "Save TC1 setpoint to NVM  (§2.3.3)");
#endif
