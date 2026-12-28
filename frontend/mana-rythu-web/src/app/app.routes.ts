import { Routes } from '@angular/router';
import { AboutPageComponent } from './pages/about.page';
import { AuthPageComponent } from './pages/auth.page';
import { CatalogPageComponent } from './pages/catalog.page';
import { HomePageComponent } from './pages/home.page';
import { PortalPageComponent } from './pages/portal.page';
import { ProductPageComponent } from './pages/product.page';
import { portalGuard } from './core/portal.guard';

export const routes: Routes = [
  { path: '', component: HomePageComponent, title: 'Mana Rythu Seva' },
  { path: 'about', component: AboutPageComponent, title: 'About | Mana Rythu Seva' },
  { path: 'commodities', component: CatalogPageComponent, title: 'Marketplace | Mana Rythu Seva' },
  { path: 'products/:id', component: ProductPageComponent, title: 'Product | Mana Rythu Seva' },
  { path: 'login', component: AuthPageComponent, title: 'Log in | Mana Rythu Seva' },
  { path: 'register', component: AuthPageComponent, title: 'Register | Mana Rythu Seva' },
  {
    path: 'portal/:role/:section',
    component: PortalPageComponent,
    canActivate: [portalGuard],
    title: 'Portal | Mana Rythu Seva',
  },
  { path: '**', redirectTo: '' },
];
