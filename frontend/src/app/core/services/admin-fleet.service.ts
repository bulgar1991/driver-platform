import { HttpClient, HttpParams } from '@angular/common/http'
import { inject, Injectable } from '@angular/core'
import { Observable } from 'rxjs'
import {
  Driver,
  DriverRequest,
  DriverPayLine,
  DriverPayRide,
  DriverRides,
  Review,
  Vehicle,
  VehicleExpiration,
  VehicleExpirationRequest,
  VehicleLog,
  VehicleRefuel,
  VehicleRefuelRequest,
  VehicleRequest,
  ManualReviewRequest,
} from '../models'
import { API_BASE_URL } from '../tokens/api-base-url.token'

/** Drivers and vehicles. Only those never used on a shift can be deleted; the others are deactivated. */
@Injectable({ providedIn: 'root' })
export class AdminFleetService {
  private readonly http = inject(HttpClient)
  private readonly api = inject(API_BASE_URL)
  private readonly url = `${this.api}/admin`

  /** Pictures are public by id, so a plain <img> can show them. */
  photoUrl(photoId: string | null): string | null {
    return photoId ? `${this.api}/photos/${photoId}` : null
  }

  drivers(includeInactive = false): Observable<Driver[]> {
    const params = new HttpParams().set('includeInactive', includeInactive)
    return this.http.get<Driver[]>(`${this.url}/drivers`, { params })
  }

  driver(id: string): Observable<Driver> {
    return this.http.get<Driver>(`${this.url}/drivers/${id}`)
  }

  /** Rides with a pickup in that month (company time zone), oldest first. */
  driverRides(
    id: string,
    year: number,
    month: number
  ): Observable<DriverRides> {
    const params = new HttpParams().set('year', year).set('month', month)
    return this.http.get<DriverRides>(`${this.url}/drivers/${id}/rides`, {
      params,
    })
  }

  /** Admins only. Null clears the pay. */
  setDriverPay(
    bookingId: string,
    amount: number | null
  ): Observable<{ amount: number | null }> {
    return this.http.put<{ amount: number | null }>(
      `${this.url}/bookings/${bookingId}/driver-pay`,
      { amount }
    )
  }

  /** Admins only: every driver with completed rides that month and their salary. */
  driverPay(year: number, month: number): Observable<DriverPayLine[]> {
    const params = new HttpParams().set('year', year).set('month', month)
    return this.http.get<DriverPayLine[]>(`${this.url}/driver-pay`, { params })
  }

  /** Admins only: every ride of the month on a shift, all drivers, with its pay. */
  driverPayRides(year: number, month: number): Observable<DriverPayRide[]> {
    const params = new HttpParams().set('year', year).set('month', month)
    return this.http.get<DriverPayRide[]>(`${this.url}/driver-pay/rides`, {
      params,
    })
  }

  saveDriver(request: DriverRequest, id?: string): Observable<Driver> {
    return id
      ? this.http.put<Driver>(`${this.url}/drivers/${id}`, request)
      : this.http.post<Driver>(`${this.url}/drivers`, request)
  }

  deleteDriver(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/drivers/${id}`)
  }

  /** Uploads a new picture, or removes it when `photo` is null. */
  setDriverPhoto(id: string, photo: Blob | null): Observable<Driver> {
    return photo
      ? this.http.put<Driver>(`${this.url}/drivers/${id}/photo`, form(photo))
      : this.http.delete<Driver>(`${this.url}/drivers/${id}/photo`)
  }

  /** The driver's personal link (always the same until regenerated). */
  driverLink(id: string): Observable<{ url: string }> {
    return this.http.get<{ url: string }>(`${this.url}/drivers/${id}/link`)
  }

  /** New link; the old one stops working. */
  rotateDriverLink(id: string): Observable<{ url: string }> {
    return this.http.post<{ url: string }>(
      `${this.url}/drivers/${id}/link`,
      null
    )
  }

  reviews(driverId?: string | null): Observable<Review[]> {
    let params = new HttpParams()
    if (driverId) {
      params = params.set('driverId', driverId)
    }
    return this.http.get<Review[]>(`${this.url}/reviews`, { params })
  }

  addReview(request: ManualReviewRequest): Observable<Review> {
    return this.http.post<Review>(`${this.url}/reviews`, request)
  }

  /** Only reviews added by hand; a client's own stay as written. */
  updateReview(id: string, request: ManualReviewRequest): Observable<Review> {
    return this.http.put<Review>(`${this.url}/reviews/${id}`, request)
  }

  deleteReview(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/reviews/${id}`)
  }

  setReviewPhoto(id: string, photo: Blob | null): Observable<Review> {
    return photo
      ? this.http.put<Review>(`${this.url}/reviews/${id}/photo`, form(photo))
      : this.http.delete<Review>(`${this.url}/reviews/${id}/photo`)
  }

  vehicles(includeInactive = false): Observable<Vehicle[]> {
    const params = new HttpParams().set('includeInactive', includeInactive)
    return this.http.get<Vehicle[]>(`${this.url}/vehicles`, { params })
  }

  saveVehicle(request: VehicleRequest, id?: string): Observable<Vehicle> {
    return id
      ? this.http.put<Vehicle>(`${this.url}/vehicles/${id}`, request)
      : this.http.post<Vehicle>(`${this.url}/vehicles`, request)
  }

  deleteVehicle(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/vehicles/${id}`)
  }

  /** Uploads a new picture, or removes it when `photo` is null. */
  setVehiclePhoto(id: string, photo: Blob | null): Observable<Vehicle> {
    return photo
      ? this.http.put<Vehicle>(`${this.url}/vehicles/${id}/photo`, form(photo))
      : this.http.delete<Vehicle>(`${this.url}/vehicles/${id}/photo`)
  }

  /** Deadlines, and refuellings between the dates (yyyy-MM-dd; default the last 12 months). */
  vehicleLog(id: string, from?: string, to?: string): Observable<VehicleLog> {
    let params = new HttpParams()
    if (from) {
      params = params.set('from', from)
    }
    if (to) {
      params = params.set('to', to)
    }
    return this.http.get<VehicleLog>(`${this.url}/vehicles/${id}/log`, {
      params,
    })
  }

  saveExpiration(
    vehicleId: string,
    request: VehicleExpirationRequest,
    id?: string
  ): Observable<VehicleExpiration> {
    const base = `${this.url}/vehicles/${vehicleId}/expirations`
    return id
      ? this.http.put<VehicleExpiration>(`${base}/${id}`, request)
      : this.http.post<VehicleExpiration>(base, request)
  }

  deleteExpiration(vehicleId: string, id: string): Observable<void> {
    return this.http.delete<void>(
      `${this.url}/vehicles/${vehicleId}/expirations/${id}`
    )
  }

  /** A higher odometer reading also becomes the car's mileage. */
  addRefuel(
    vehicleId: string,
    request: VehicleRefuelRequest
  ): Observable<VehicleRefuel> {
    return this.http.post<VehicleRefuel>(
      `${this.url}/vehicles/${vehicleId}/refuels`,
      request
    )
  }

  deleteRefuel(vehicleId: string, id: string): Observable<void> {
    return this.http.delete<void>(
      `${this.url}/vehicles/${vehicleId}/refuels/${id}`
    )
  }
}

function form(photo: Blob): FormData {
  const data = new FormData()
  data.append('file', photo, 'photo.jpg')
  return data
}
