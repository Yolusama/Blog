import {
    HubConnection,
    HubConnectionBuilder,
    HubConnectionState,
    LogLevel,
} from '@microsoft/signalr'
import { baseUrl } from './Request'
import stateStorage from './StateStorage'
import type { User } from '../api/user'

/** 后端 SignalR Hub 端点（见 ASP.NET Core MapHub("/ws-hub")）。 */
const HUB_URL = `${baseUrl}/ws-hub`
/** 服务端推送消息时调用的方法名。 */
const RECEIVE_NOTIFY = 'ReceiveNotify'
const RECEIVE_MESSAGE = 'ReceiveMessage'
/** 首次连接及断线重连的间隔（毫秒）；数组耗尽后停止重试。 */
const RETRY_DELAYS = [0, 2000, 5000, 10000, 30000]

export type NotificationMessageHandler = (payload: unknown) => void

let connection: HubConnection | null = null
let startTask: Promise<void> | null = null
let stopRequested = false
const handlers = new Set<NotificationMessageHandler>()

function getConnection(): HubConnection {
    if (connection) return connection
    connection = new HubConnectionBuilder()
        .withUrl(HUB_URL, {
            // 每次握手/重连时重新取 token，登录态刷新后无需重建连接
            accessTokenFactory: () => stateStorage.get<User>('User')?.token ?? '',
        })
        .withAutomaticReconnect(RETRY_DELAYS)
        .configureLogging(LogLevel.Warning)
        .build()
    connection.on(RECEIVE_NOTIFY, (payload: unknown) => {
        for (const handler of handlers) {
            handler(payload)
        }
    })
    connection.on(RECEIVE_MESSAGE,(payload:unknown)=>{

    })
    return connection
}

function sleep(ms: number) {
    return new Promise<void>(resolve => setTimeout(resolve, ms))
}

async function startConnection(target: HubConnection): Promise<void> {
    for (const delay of RETRY_DELAYS) {
        if (stopRequested || connection !== target) return
        if (delay > 0) await sleep(delay)
        if (stopRequested || connection !== target) return
        if (target.state !== HubConnectionState.Disconnected) return
        try {
            await target.start()
            return
        } catch (error) {
            console.warn('[NotificationHub] 连接 /ws-hub 失败，稍后重试', error)
        }
    }
}

/**
 * 订阅服务端 ReceiveMessage 推送，首次订阅时建立 WebSocket 连接。
 * 返回取消订阅函数；全部取消后连接会自动关闭。
 */
export function subscribeNotification(handler: NotificationMessageHandler): () => void {
    handlers.add(handler)
    stopRequested = false
    if (!startTask) {
        const target = getConnection()
        startTask = startConnection(target).finally(() => {
            startTask = null
        })
    }
    return () => {
        handlers.delete(handler)
        if (handlers.size === 0) {
            void stopNotificationHub()
        }
    }
}

/** 关闭连接（如退出登录时调用）；之后再次 subscribe 会重新建立连接。 */
export async function stopNotificationHub(): Promise<void> {
    stopRequested = true
    startTask = null
    const current = connection
    connection = null
    if (!current) return
    try {
        await current.stop()
    } catch {
        // 连接尚未建立成功时 stop 会失败，忽略即可
    }
}
