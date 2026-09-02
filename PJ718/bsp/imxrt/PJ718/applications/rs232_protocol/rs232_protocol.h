/*
 * RS232 Control Protocol V3.0 — Master (上位机) API
 *
 * Implements the host side of the RS232_control_protocol.pdf
 * (Chengdu Yexian Technology, 成都业贤科技).
 *
 * PJ718 acts as the HOST (上位机), sending commands to a slave
 * device (下位机) such as a TCM temperature controller.
 *
 *   HOST (PJ718)  ── UART2 ──►  SLAVE (温控模块)
 *
 * ========================  PROTOCOL SUMMARY  ===========================
 *
 *  Physical:  UART2, 57600 baud, 8 data bits, 1 stop bit, no parity
 *  Encoding:  ASCII, each command / response terminated by \r (0x0D)
 *  Timing:    ≥ 50 ms between successive commands (§4.6)
 *
 *  --- SET (§2.1) ---
 *    HOST:  MODULENAME:PARAMNAME=VALUE\r
 *    SLAVE: CMD:REPLY=1\r                   (success)
 *           CMD:REPLY=N\r                   (error, N = 0,2..7)
 *
 *  --- QUERY (§2.2) ---
 *    HOST:  MODULENAME:PARAMNAME?\r
 *    SLAVE: MODULENAME:PARAMNAME=VALUE\r    (success)
 *           CMD:REPLY=N\r                   (error)
 *
 *  --- SAVE (§2.3) ---
 *    HOST:  MODULENAME:PARAMNAME!\r
 *    SLAVE: CMD:REPLY=8\r                   (success)
 *           CMD:REPLY=N\r                   (error)
 *
 *  --- Address (§7) ---
 *    Append @X to target a specific slave (X = 0..254, 255 = broadcast).
 *
 *  --- XOR Checksum (§8) ---
 *    Append #YY where YY = XOR of all preceding bytes as 2 uppercase hex.
 *
 * ========================  ERROR CODES (§5)  ===========================
 *    0 = MODULENAME / PARAMNAME not found
 *    1 = SET executed successfully
 *    2 = PARAMNAME not found
 *    3 = command forbidden
 *    4 = value out of range
 *    5 = other / unknown error
 *    6 = syntax error
 *    7 = checksum error
 *    8 = SAVE executed successfully
 */

#ifndef _RS232_PROTOCOL_H
#define _RS232_PROTOCOL_H

#include <rtthread.h>

#ifdef __cplusplus
extern "C" {
#endif

/*===========================================================================
 * Error codes — returned by rs232_query / rs232_set / rs232_save
 *===========================================================================*/
enum
{
    RS232_ERR_NOT_FOUND  = 0,   /* slave replied CMD:REPLY=0           */
    RS232_OK_SET         = 1,   /* slave replied CMD:REPLY=1           */
    RS232_ERR_PARAM      = 2,   /* slave replied CMD:REPLY=2           */
    RS232_ERR_FORBIDDEN  = 3,   /* slave replied CMD:REPLY=3           */
    RS232_ERR_RANGE      = 4,   /* slave replied CMD:REPLY=4           */
    RS232_ERR_UNKNOWN    = 5,   /* slave replied CMD:REPLY=5           */
    RS232_ERR_SYNTAX     = 6,   /* slave replied CMD:REPLY=6           */
    RS232_ERR_CHECKSUM   = 7,   /* slave replied CMD:REPLY=7           */
    RS232_OK_SAVE        = 8,   /* slave replied CMD:REPLY=8           */

    /* Local errors (negative, never collide with slave error codes)   */
    RS232_ERR_TIMEOUT    = -1,  /* no response from slave              */
    RS232_ERR_IO         = -2,  /* UART send / receive failure         */
    RS232_ERR_FORMAT     = -3,  /* unparseable response from slave     */
};

/*===========================================================================
 * Public API
 *===========================================================================*/

/**
 * @brief  Initialise UART2 for RS232 master communication.
 *         Called automatically by INIT_APP_EXPORT.
 *         Call manually if you need explicit control over timing.
 * @return 0 on success, negative on error.
 */
int rs232_master_init(void);

/**
 * @brief  Query a parameter from the slave device (§2.2).
 * @param  module      Module name, e.g. "TC1".
 * @param  param       Parameter name, e.g. "TCADJUSTTEMP".
 * @param  value[out]  Buffer to receive the ASCII value string.
 * @param  value_sz    Size of @p value buffer.
 * @param  timeout_ms  Max wait for response (milliseconds).
 * @return On success: number of bytes written to @p value.
 *         On error:   a negative RS232_ERR_* code.
 */
int rs232_query(const char *module, const char *param,char *value, int value_sz, int timeout_ms);

/**
 * @brief  Set a parameter on the slave device (§2.1).
 * @return RS232_OK_SET (1) on success, or a negative RS232_ERR_* code.
 */
int rs232_set(const char *module, const char *param,
              const char *value, int timeout_ms);

/**
 * @brief  Save a parameter on the slave device (§2.3).
 * @return RS232_OK_SAVE (8) on success, or a negative RS232_ERR_* code.
 */
int rs232_save(const char *module, const char *param, int timeout_ms);

/**
 * @brief  Set the target slave address for subsequent commands (§7).
 *         Default is 0.  Set to 255 for broadcast.
 */
void rs232_set_target_addr(uint8_t addr);

/** @brief  Get current target slave address. */
uint8_t rs232_get_target_addr(void);

/**
 * @brief  Enable / disable XOR checksum on subsequent commands (§8).
 *         Default is disabled (0).  Set to 1 to enable.
 */
void rs232_set_use_checksum(int on);

/** @brief  Get current checksum setting. */
int rs232_get_use_checksum(void);

#ifdef __cplusplus
}
#endif

#endif /* _RS232_PROTOCOL_H */
