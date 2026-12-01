import { HttpClient, HttpParams } from '@angular/common/http'
import { inject, Injectable } from '@angular/core'
import { Observable } from 'rxjs'
import { MessageDetail, MessageList, MessageQuery } from '../models'
import { API_BASE_URL } from '../tokens/api-base-url.token'

/** Admin → Messages: the WhatsApp and emails sent to drivers and clients. */
@Injectable({ providedIn: 'root' })
export class AdminMessagesService {
  private readonly http = inject(HttpClient)
  private readonly url = `${inject(API_BASE_URL)}/admin/messages`

  list(query: MessageQuery): Observable<MessageList> {
    let params = new HttpParams()
    for (const [key, value] of Object.entries(query)) {
      if (value !== null && value !== '' && value !== 'Any') {
        params = params.set(key, String(value))
      }
    }
    return this.http.get<MessageList>(this.url, { params })
  }

  /** The message written out, to send from the office's own WhatsApp (wa.me). */
  whatsApp(id: number): Observable<{ phone: string; text: string }> {
    return this.http.get<{ phone: string; text: string }>(
      `${this.url}/${id}/whatsapp`
    )
  }

  detail(id: number): Observable<MessageDetail> {
    return this.http.get<MessageDetail>(`${this.url}/${id}`)
  }

  resend(id: number): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/resend`, null)
  }
}
