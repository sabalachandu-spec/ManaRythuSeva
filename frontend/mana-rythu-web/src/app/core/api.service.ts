import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface UserResponse {
  id: string;
  email: string;
  fullName: string;
  phone: string | null;
  role: 'farmer' | 'buyer' | 'admin';
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: UserResponse;
}

export interface Commodity {
  id: string;
  name: string;
  category: string | null;
  defaultUnit: string;
  description: string | null;
  isActive: boolean;
}

export interface ListingImage {
  id: string;
  imageUrl: string;
  altText: string | null;
  displayOrder: number;
  isPrimary: boolean;
}

export interface ProductListing {
  id: string;
  farmerId: string;
  commodityId: string;
  commodityName: string;
  title: string;
  description: string | null;
  quantity: number;
  unit: string;
  pricePerUnit: number;
  availableFrom: string | null;
  availableUntil: string | null;
  status: string;
  images: ListingImage[];
}

export interface ListingImageRequest {
  imageUrl: string;
  altText?: string;
  displayOrder: number;
  isPrimary: boolean;
}

export interface ProductListingRequest {
  commodityId: string;
  title: string;
  description?: string;
  quantity: number;
  unit: string;
  pricePerUnit: number;
  status: 'draft' | 'active' | 'inactive';
  images: ListingImageRequest[];
}

export interface BuyerOffer {
  id: string;
  buyerId: string;
  listingId: string;
  listingTitle: string;
  offeredQuantity: number;
  offeredPricePerUnit: number;
  message: string | null;
  status: string;
  expiresAt: string | null;
  createdAt: string;
}

export interface OrderItem {
  id: string;
  listingId: string;
  commodityId: string;
  quantity: number;
  unit: string;
  unitPrice: number;
  lineTotal: number;
}

export interface PurchaseOrder {
  id: string;
  orderNumber: string;
  buyerId: string;
  farmerId: string;
  status: string;
  subtotal: number;
  deliveryAddress: string | null;
  deliveryDate: string | null;
  notes: string | null;
  createdAt: string;
  items: OrderItem[];
}

export interface FarmerProfile {
  id: string;
  userId: string;
  fullName: string;
  phone: string | null;
  farmName: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  farmSizeAcres: number | null;
}

export interface BuyerProfile {
  id: string;
  userId: string;
  fullName: string;
  phone: string | null;
  organizationName: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  postalCode: string | null;
  taxNumber: string | null;
}

const API_BASE_URL = 'http://localhost:5246';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  register(request: {
    email: string;
    password: string;
    fullName: string;
    role: 'farmer' | 'buyer';
  }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${API_BASE_URL}/api/auth/register`, request);
  }

  login(request: { email: string; password: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${API_BASE_URL}/api/auth/login`, request);
  }

  getCommodities(): Observable<Commodity[]> {
    return this.http.get<Commodity[]>(`${API_BASE_URL}/api/commodities`);
  }

  getListings(): Observable<ProductListing[]> {
    return this.http.get<ProductListing[]>(`${API_BASE_URL}/api/listings`);
  }

  getMyListings(): Observable<ProductListing[]> {
    return this.http.get<ProductListing[]>(`${API_BASE_URL}/api/listings/mine`);
  }

  getListing(id: string): Observable<ProductListing> {
    return this.http.get<ProductListing>(`${API_BASE_URL}/api/listings/${id}`);
  }

  createListing(request: ProductListingRequest): Observable<ProductListing> {
    return this.http.post<ProductListing>(`${API_BASE_URL}/api/listings`, request);
  }

  getFarmerProfile(userId: string): Observable<FarmerProfile> {
    return this.http.get<FarmerProfile>(`${API_BASE_URL}/api/farmers/${userId}`);
  }

  getBuyerProfile(userId: string): Observable<BuyerProfile> {
    return this.http.get<BuyerProfile>(`${API_BASE_URL}/api/buyers/${userId}`);
  }

  getOffers(): Observable<BuyerOffer[]> {
    return this.http.get<BuyerOffer[]>(`${API_BASE_URL}/api/offers`);
  }

  createOffer(
    listingId: string,
    request: { offeredQuantity: number; offeredPricePerUnit: number; message?: string },
  ): Observable<BuyerOffer> {
    return this.http.post<BuyerOffer>(`${API_BASE_URL}/api/offers/${listingId}`, request);
  }

  decideOffer(id: string, status: 'accepted' | 'rejected'): Observable<BuyerOffer> {
    return this.http.put<BuyerOffer>(`${API_BASE_URL}/api/offers/${id}/decision`, { status });
  }

  getOrders(): Observable<PurchaseOrder[]> {
    return this.http.get<PurchaseOrder[]>(`${API_BASE_URL}/api/orders`);
  }

  updateOrderStatus(
    id: string,
    status: 'confirmed' | 'in_transit' | 'delivered' | 'cancelled',
  ): Observable<PurchaseOrder> {
    return this.http.put<PurchaseOrder>(`${API_BASE_URL}/api/orders/${id}/status`, { status });
  }
}
